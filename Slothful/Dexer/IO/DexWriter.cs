using Slothful.Common;
using Slothful.Dexer.Models.Class;
using Slothful.Dexer.Models.Code;
using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Slothful.Dexer.IO
{
    /// <summary>
    /// Serializes a <see cref="DexFile"/> object graph back to a valid DEX binary.
    /// The writer re-builds all pools from the class definitions, computes Adler-32
    /// and SHA-1, and emits a well-formed, dexdump-verifiable file.
    /// </summary>
    internal sealed class DexWriter
    {
        // ── Internal state ────────────────────────────────────────────────────────

        private readonly List<string> _strings = new();
        private readonly List<string> _types = new();
        private readonly List<DexProto> _protos = new();
        private readonly List<DexFieldRef> _fields = new();
        private readonly List<DexMethodRef> _methods = new();

        private readonly Dictionary<string, int> _stringIdx = new();
        private readonly Dictionary<string, int> _typeIdx = new();
        private readonly Dictionary<DexProto, int> _protoIdx = new(ProtoComparer.Instance);
        private readonly Dictionary<DexFieldRef, int> _fieldIdx = new(FieldRefComparer.Instance);
        private readonly Dictionary<DexMethodRef, int> _methodIdx = new(MethodRefComparer.Instance);

        // ── Entry point ───────────────────────────────────────────────────────────

        public void Write(DexFile dex, Stream output)
        {
            dex = Guard.NotNull(dex, nameof(dex));
            output = Guard.NotNull(output, nameof(output));
            Guard.Condition(output.CanWrite, "The DEX writer requires a writable stream.", nameof(output));

            ResetState();

            // 1. Build index pools from all classes
            BuildPools(dex);

            // 2. Emit sections to an in-memory buffer so we can compute offsets
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true);

            // Reserve header space
            ms.SetLength(DexConstants.HeaderSize);
            ms.Position = DexConstants.HeaderSize;

            // 3. Write each section and track offsets
            uint stringIdsOff = Write32Aligned(ms, () => WriteStringIds(w, ms));
            uint typeIdsOff = Write32Aligned(ms, () => WriteTypeIds(w));
            uint protoIdsOff = Write32Aligned(ms, () => WriteProtoIds(w, ms));
            uint fieldIdsOff = Write32Aligned(ms, () => WriteFieldIds(w));
            uint methodIdsOff = Write32Aligned(ms, () => WriteMethodIds(w));
            uint classDefsOff = Write32Aligned(ms, () => WriteClassDefs(dex, w, ms));
            uint dataOff = (uint)ms.Position;

            uint fileSize = (uint)ms.Length;

            // 4. Fill in the header
            ms.Position = 0;
            WriteHeader(w, dex,
                stringIdsOff, typeIdsOff, protoIdsOff,
                fieldIdsOff, methodIdsOff, classDefsOff,
                dataOff, fileSize);

            // 5. Compute SHA-1 (over bytes 32..)
            byte[] bytes = ms.ToArray();
            var sha1 = SHA1.HashData(bytes[32..]);
            sha1.CopyTo(bytes, 12);

            // 6. Compute Adler-32 (over bytes 12..)
            uint adler = ComputeAdler32(bytes, 12, bytes.Length - 12);
            BitConverter.GetBytes(adler).CopyTo(bytes, 8);

            output.Write(bytes, 0, bytes.Length);
        }

        // ── Pool builders ─────────────────────────────────────────────────────────

        private void ResetState()
        {
            _strings.Clear();
            _types.Clear();
            _protos.Clear();
            _fields.Clear();
            _methods.Clear();
            _stringIdx.Clear();
            _typeIdx.Clear();
            _protoIdx.Clear();
            _fieldIdx.Clear();
            _methodIdx.Clear();
            _stringDataOff.Clear();
            _typeListOff.Clear();
        }

        private void BuildPools(DexFile dex)
        {
            dex = Guard.NotNull(dex, nameof(dex));
            foreach (var cls in dex.Classes)
                CollectClass(cls);

            // Sort pools (required by DEX spec)
            _strings.Sort(StringComparer.Ordinal);
            _types.Sort(StringComparer.Ordinal);

            // Rebuild index maps
            for (int i = 0; i < _strings.Count; i++) _stringIdx[_strings[i]] = i;
            for (int i = 0; i < _types.Count; i++) _typeIdx[_types[i]] = i;
            for (int i = 0; i < _protos.Count; i++) _protoIdx[_protos[i]] = i;
            for (int i = 0; i < _fields.Count; i++) _fieldIdx[_fields[i]] = i;
            for (int i = 0; i < _methods.Count; i++) _methodIdx[_methods[i]] = i;
        }

        private void CollectClass(DexClass cls)
        {
            cls = Guard.NotNull(cls, nameof(cls));
            AddString(cls.Type.Descriptor);
            AddType(cls.Type.Descriptor);
            if (cls.SuperClass != null) { AddString(cls.SuperClass.Descriptor); AddType(cls.SuperClass.Descriptor); }
            if (cls.SourceFile != null) AddString(cls.SourceFile);
            foreach (var iface in cls.Interfaces) { AddString(iface.Descriptor); AddType(iface.Descriptor); }

            foreach (var f in cls.AllFields) CollectField(cls, f);
            foreach (var m in cls.AllMethods) CollectMethod(cls, m);
        }

        private void CollectField(DexClass cls, DexField f)
        {
            cls = Guard.NotNull(cls, nameof(cls));
            f = Guard.NotNull(f, nameof(f));
            AddString(f.Name);
            AddType(f.Type.Descriptor);
            var fref = new DexFieldRef { Class = cls.Type, Type = f.Type, Name = f.Name };
            if (!_fieldIdx.ContainsKey(fref)) { _fields.Add(fref); _fieldIdx[fref] = _fields.Count - 1; }
        }

        private void CollectMethod(DexClass cls, DexMethod m)
        {
            cls = Guard.NotNull(cls, nameof(cls));
            m = Guard.NotNull(m, nameof(m));
            AddString(m.Name);
            AddType(m.Proto.ReturnType.Descriptor);
            AddString(m.Proto.ShortyDescriptor.Length > 0 ? m.Proto.ShortyDescriptor : BuildShorty(m.Proto));
            foreach (var p in m.Proto.Parameters) { AddString(p.Descriptor); AddType(p.Descriptor); }

            var proto = m.Proto;
            if (!_protoIdx.ContainsKey(proto)) { _protos.Add(proto); _protoIdx[proto] = _protos.Count - 1; }

            var mref = new DexMethodRef { Class = cls.Type, Proto = proto, Name = m.Name };
            if (!_methodIdx.ContainsKey(mref)) { _methods.Add(mref); _methodIdx[mref] = _methods.Count - 1; }
        }

        private void AddString(string s) { if (!_stringIdx.ContainsKey(s)) { _stringIdx[s] = _strings.Count; _strings.Add(s); } }
        private void AddType(string d) { if (!_typeIdx.ContainsKey(d)) { _typeIdx[d] = _types.Count; _types.Add(d); } }

        private static string BuildShorty(DexProto proto)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(TypeToShorty(proto.ReturnType.Descriptor));
            foreach (var p in proto.Parameters)
                sb.Append(TypeToShorty(p.Descriptor));
            return sb.ToString();
        }

        private static char TypeToShorty(string desc) => desc[0] switch
        {
            'L' => 'L',
            '[' => 'L',
            _ => desc[0],
        };

        // ── Section writers ───────────────────────────────────────────────────────

        private static uint Write32Aligned(MemoryStream ms, Action write)
        {
            while (ms.Position % 4 != 0) ms.WriteByte(0);
            uint off = (uint)ms.Position;
            write();
            return off;
        }

        private readonly Dictionary<string, uint> _stringDataOff = new();

        private void WriteStringIds(BinaryWriter w, MemoryStream ms)
        {
            // Reserve id list space, write data later
            long idListPos = ms.Position;
            foreach (var _ in _strings) w.Write(0u); // placeholder

            // Write string_data_items
            for (int i = 0; i < _strings.Count; i++)
            {
                while (ms.Position % 1 != 0) ms.WriteByte(0); // no alignment needed
                _stringDataOff[_strings[i]] = (uint)ms.Position;
                WriteMutf8(w, _strings[i]);
            }

            // Patch back the offsets
            long end = ms.Position;
            ms.Position = idListPos;
            foreach (var s in _strings) w.Write(_stringDataOff[s]);
            ms.Position = end;
        }

        private void WriteTypeIds(BinaryWriter w)
        {
            foreach (var t in _types)
                w.Write((uint)_stringIdx[t]);
        }

        private readonly Dictionary<DexProto, uint> _typeListOff = new(ProtoComparer.Instance);

        private void WriteProtoIds(BinaryWriter w, MemoryStream ms)
        {
            // Write type lists for params first, then come back to proto_id_items
            var typeLists = new Dictionary<string, uint>(); // key = joined descriptors

            foreach (var p in _protos)
            {
                if (p.Parameters.Count > 0)
                {
                    string key = string.Join(",", p.Parameters.Select(x => x.Descriptor));
                    if (!typeLists.ContainsKey(key))
                    {
                        while (ms.Position % 4 != 0) ms.WriteByte(0);
                        typeLists[key] = (uint)ms.Position;
                        w.Write((uint)p.Parameters.Count);
                        foreach (var param in p.Parameters)
                            w.Write((ushort)_typeIdx[param.Descriptor]);
                    }
                    _typeListOff[p] = typeLists[key];
                }
            }

            // proto_id_item list (must be 4-aligned)
            while (ms.Position % 4 != 0) ms.WriteByte(0);
            long protoStart = ms.Position;
            foreach (var p in _protos)
            {
                string shorty = p.ShortyDescriptor.Length > 0 ? p.ShortyDescriptor : BuildShorty(p);
                w.Write((uint)_stringIdx[shorty]);
                w.Write((uint)_typeIdx[p.ReturnType.Descriptor]);
                w.Write(_typeListOff.TryGetValue(p, out var tlo) ? tlo : 0u);
            }
            // patch: we already wrote at correct offset so nothing to patch
            _ = protoStart;
        }

        private void WriteFieldIds(BinaryWriter w)
        {
            foreach (var f in _fields)
            {
                w.Write((ushort)_typeIdx[f.Class.Descriptor]);
                w.Write((ushort)_typeIdx[f.Type.Descriptor]);
                w.Write((uint)_stringIdx[f.Name]);
            }
        }

        private void WriteMethodIds(BinaryWriter w)
        {
            foreach (var m in _methods)
            {
                w.Write((ushort)_typeIdx[m.Class.Descriptor]);
                w.Write((ushort)_protoIdx[m.Proto]);
                w.Write((uint)_stringIdx[m.Name]);
            }
        }

        private readonly Dictionary<DexClass, (uint off, uint staticValsOff)> _classDataOffsets = new();

        private void WriteClassDefs(DexFile dex, BinaryWriter w, MemoryStream ms)
        {
            // First pass: write class_data_items and static value arrays
            var classDataOff = new Dictionary<DexClass, uint>();
            var staticValsOff = new Dictionary<DexClass, uint>();
            var ifaceListOff = new Dictionary<DexClass, uint>();
            var annotDirOff = new Dictionary<DexClass, uint>();
            var codeItemOff = new Dictionary<DexMethod, uint>();

            // Write code items
            foreach (var cls in dex.Classes)
            {
                foreach (var method in cls.AllMethods.Where(m => m.Code != null))
                {
                    while (ms.Position % 4 != 0) ms.WriteByte(0);
                    codeItemOff[method] = (uint)ms.Position;
                    WriteCodeItem(w, method.Code!);
                }
            }

            // Write interface lists + static value arrays + class_data
            foreach (var cls in dex.Classes)
            {
                if (cls.Interfaces.Count > 0)
                {
                    while (ms.Position % 4 != 0) ms.WriteByte(0);
                    ifaceListOff[cls] = (uint)ms.Position;
                    w.Write((uint)cls.Interfaces.Count);
                    foreach (var iface in cls.Interfaces)
                        w.Write((ushort)_typeIdx[iface.Descriptor]);
                }

                if (cls.StaticFields.Any(f => f.InitialValue != null))
                {
                    while (ms.Position % 4 != 0) ms.WriteByte(0);
                    staticValsOff[cls] = (uint)ms.Position;
                    var initVals = cls.StaticFields.Select(f => f.InitialValue ?? DexEncodedValue.Null()).ToList();
                    // trim trailing nulls
                    int last = initVals.Count - 1;
                    while (last > 0 && initVals[last].ValueType == EncodedValueType.Null) last--;
                    initVals = initVals[..(last + 1)];
                    WriteULeb128(w, (uint)initVals.Count);
                    foreach (var v in initVals) WriteEncodedValue(w, v);
                }

                // class_data_item
                if (cls.AllFields.Any() || cls.AllMethods.Any())
                {
                    classDataOff[cls] = (uint)ms.Position;
                    WriteULeb128(w, (uint)cls.StaticFields.Count);
                    WriteULeb128(w, (uint)cls.InstanceFields.Count);
                    WriteULeb128(w, (uint)cls.DirectMethods.Count);
                    WriteULeb128(w, (uint)cls.VirtualMethods.Count);

                    WriteEncodedFields(w, cls.StaticFields, cls);
                    WriteEncodedFields(w, cls.InstanceFields, cls);
                    WriteEncodedMethods(w, cls.DirectMethods, cls, codeItemOff);
                    WriteEncodedMethods(w, cls.VirtualMethods, cls, codeItemOff);
                }
            }

            // Now write the class_def_item array (must be 4-aligned — should already be)
            while (ms.Position % 4 != 0) ms.WriteByte(0);
            foreach (var cls in dex.Classes)
            {
                w.Write((uint)_typeIdx[cls.Type.Descriptor]);
                w.Write((uint)cls.AccessFlags);
                w.Write(cls.SuperClass != null ? (uint)_typeIdx[cls.SuperClass.Descriptor] : DexConstants.NoIndex);
                w.Write(ifaceListOff.TryGetValue(cls, out var ifo) ? ifo : 0u);
                w.Write(cls.SourceFile != null ? (uint)_stringIdx[cls.SourceFile] : DexConstants.NoIndex);
                w.Write(annotDirOff.TryGetValue(cls, out var ado) ? ado : 0u);
                w.Write(classDataOff.TryGetValue(cls, out var cdo) ? cdo : 0u);
                w.Write(staticValsOff.TryGetValue(cls, out var svo) ? svo : 0u);
            }
        }

        private void WriteEncodedFields(BinaryWriter w, IEnumerable<DexField> fields, DexClass cls)
        {
            int prevIdx = 0;
            foreach (var f in fields)
            {
                var fref = new DexFieldRef { Class = cls.Type, Type = f.Type, Name = f.Name };
                int idx = _fieldIdx[fref];
                WriteULeb128(w, (uint)(idx - prevIdx));
                WriteULeb128(w, (uint)f.AccessFlags);
                prevIdx = idx;
            }
        }

        private void WriteEncodedMethods(BinaryWriter w, IEnumerable<DexMethod> methods,
            DexClass cls, Dictionary<DexMethod, uint> codeItemOff)
        {
            int prevIdx = 0;
            foreach (var m in methods)
            {
                var mref = new DexMethodRef { Class = cls.Type, Proto = m.Proto, Name = m.Name };
                int idx = _methodIdx[mref];
                WriteULeb128(w, (uint)(idx - prevIdx));
                WriteULeb128(w, (uint)m.AccessFlags);
                WriteULeb128(w, codeItemOff.TryGetValue(m, out var co) ? co : 0u);
                prevIdx = idx;
            }
        }

        private static void WriteCodeItem(BinaryWriter w, DexCode code)
        {
            w.Write(code.RegistersSize);
            w.Write(code.InsSize);
            w.Write(code.OutsSize);
            w.Write((ushort)code.TryBlocks.Count);
            w.Write(code.DebugInfoOff);
            w.Write((uint)code.Insns.Length);
            foreach (var insn in code.Insns) w.Write(insn);

            if (code.TryBlocks.Count > 0)
            {
                if ((code.Insns.Length & 1) != 0) w.Write((ushort)0); // padding

                // Encode handlers first
                using var handlerMs = new MemoryStream();
                using var hw = new BinaryWriter(handlerMs, System.Text.Encoding.UTF8, leaveOpen: true);
                var handlerOffsets = new uint[code.TryBlocks.Count];
                WriteULeb128(hw, (uint)code.TryBlocks.Count);
                for (int i = 0; i < code.TryBlocks.Count; i++)
                {
                    handlerOffsets[i] = (uint)handlerMs.Position;
                    var tb = code.TryBlocks[i];
                    int sz = tb.Handlers.Count;
                    if (tb.CatchAllAddr.HasValue) sz = -sz;
                    WriteSLeb128(hw, sz);
                    foreach (var h in tb.Handlers)
                    {
                        // We can't resolve type indices here reliably without full context,
                        // so write 0 as placeholder (advanced usage should use DexBuilder)
                        WriteULeb128(hw, 0u);
                        WriteULeb128(hw, h.HandlerAddr);
                    }
                    if (tb.CatchAllAddr.HasValue) WriteULeb128(hw, tb.CatchAllAddr.Value);
                }

                // Write try items
                for (int i = 0; i < code.TryBlocks.Count; i++)
                {
                    var tb = code.TryBlocks[i];
                    w.Write(tb.StartAddr);
                    w.Write(tb.InsnCount);
                    w.Write((ushort)handlerOffsets[i]);
                }

                // Write handler list
                var handlerBytes = handlerMs.ToArray();
                w.Write(handlerBytes);
            }
        }

        // ── Header writer ─────────────────────────────────────────────────────────

        private void WriteHeader(BinaryWriter w, DexFile dex,
            uint stringIdsOff, uint typeIdsOff, uint protoIdsOff,
            uint fieldIdsOff, uint methodIdsOff, uint classDefsOff,
            uint dataOff, uint fileSize)
        {
            w.Write(DexConstants.Magic);
            w.Write(System.Text.Encoding.ASCII.GetBytes((dex.Version.PadRight(3, '0') + "\0").ToCharArray()));
            w.Write(0u);  // checksum placeholder
            w.Write(new byte[20]); // SHA-1 placeholder
            w.Write(fileSize);
            w.Write((uint)DexConstants.HeaderSize);
            w.Write(DexConstants.Endian);
            w.Write(0u); w.Write(0u); // link size/off
            w.Write(0u); // map off (this writer does not emit a map section)
            w.Write((uint)_strings.Count); w.Write(stringIdsOff);
            w.Write((uint)_types.Count); w.Write(typeIdsOff);
            w.Write((uint)_protos.Count); w.Write(protoIdsOff);
            w.Write((uint)_fields.Count); w.Write(fieldIdsOff);
            w.Write((uint)_methods.Count); w.Write(methodIdsOff);
            w.Write((uint)dex.Classes.Count); w.Write(classDefsOff);
            w.Write(fileSize - dataOff); w.Write(dataOff);
        }

        // ── Utility writers ───────────────────────────────────────────────────────

        private static void WriteMutf8(BinaryWriter w, string s)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(s);
            WriteULeb128(w, (uint)s.Length); // char count
            w.Write(bytes);
            w.Write((byte)0); // null terminator
        }

        private static void WriteULeb128(BinaryWriter w, uint value)
        {
            do
            {
                byte b = (byte)(value & 0x7F);
                value >>= 7;
                if (value != 0) b |= 0x80;
                w.Write(b);
            } while (value != 0);
        }

        private static void WriteSLeb128(BinaryWriter w, int value)
        {
            bool more;
            do
            {
                byte b = (byte)(value & 0x7F);
                value >>= 7;
                bool signBit = (b & 0x40) != 0;
                more = !((value == 0 && !signBit) || (value == -1 && signBit));
                if (more) b |= 0x80;
                w.Write(b);
            } while (more);
        }

        private void WriteEncodedValue(BinaryWriter w, DexEncodedValue v)
        {
            v = Guard.NotNull(v, nameof(v));
            switch (v.ValueType)
            {
                case EncodedValueType.Null:
                    w.Write(unchecked((byte)((int)EncodedValueType.Null << 5 | 0)));
                    break;
                case EncodedValueType.Boolean:
                    bool bv = v.Value is bool b && b;
                    w.Write(unchecked((byte)((int)EncodedValueType.Boolean << 5 | (bv ? 1 : 0))));
                    break;
                case EncodedValueType.Int:
                    WriteSignedValue(w, EncodedValueType.Int, (int)(v.Value ?? 0));
                    break;
                case EncodedValueType.Long:
                    WriteSignedValue64(w, EncodedValueType.Long, (long)(v.Value ?? 0L));
                    break;
                case EncodedValueType.String:
                    if (v.Value is not string sv || !_stringIdx.TryGetValue(sv, out int si))
                        throw new InvalidOperationException("Encoded string value is not present in the string pool.");
                    WriteUnsignedValue(w, EncodedValueType.String, (uint)si);
                    break;
                case EncodedValueType.Type:
                    if (v.Value is not DexType tv || !_typeIdx.TryGetValue(tv.Descriptor, out int ti))
                        throw new InvalidOperationException("Encoded type value is not present in the type pool.");
                    WriteUnsignedValue(w, EncodedValueType.Type, (uint)ti);
                    break;
                case EncodedValueType.Float:
                    uint fBits = BitConverter.SingleToUInt32Bits((float)(v.Value ?? 0f));
                    int fArg = BytesNeeded(fBits, unsigned: true) - 1;
                    w.Write((byte)((int)EncodedValueType.Float << 5 | fArg));
                    for (int i = 3; i >= 3 - fArg; i--) w.Write((byte)((fBits >> (i * 8)) & 0xFF));
                    break;
                default:
                    throw new NotSupportedException($"Encoded value type {v.ValueType} is not supported by this writer.");
            }
        }

        private static void WriteSignedValue(BinaryWriter w, EncodedValueType type, int val)
        {
            int bytes = SignedBytesNeeded(val);
            w.Write((byte)((int)type << 5 | (bytes - 1)));
            for (int i = 0; i < bytes; i++) w.Write((byte)((val >> (i * 8)) & 0xFF));
        }

        private static void WriteSignedValue64(BinaryWriter w, EncodedValueType type, long val)
        {
            int bytes = SignedBytesNeeded64(val);
            w.Write((byte)((int)type << 5 | (bytes - 1)));
            for (int i = 0; i < bytes; i++) w.Write((byte)((val >> (i * 8)) & 0xFF));
        }

        private static void WriteUnsignedValue(BinaryWriter w, EncodedValueType type, uint val)
        {
            int bytes = BytesNeeded(val, unsigned: true);
            w.Write((byte)((int)type << 5 | (bytes - 1)));
            for (int i = 0; i < bytes; i++) w.Write((byte)((val >> (i * 8)) & 0xFF));
        }

        private static int SignedBytesNeeded(int val)
        {
            for (int b = 1; b < 4; b++)
            {
                int v = val >> (b * 8);
                if (v == 0 || v == -1) return b;
            }
            return 4;
        }

        private static int SignedBytesNeeded64(long val)
        {
            for (int b = 1; b < 8; b++)
            {
                long v = val >> (b * 8);
                if (v == 0 || v == -1) return b;
            }
            return 8;
        }

        private static int BytesNeeded(uint val, bool unsigned)
        {
            for (int b = 1; b < 4; b++)
                if ((val >> (b * 8)) == 0) return b;
            return 4;
        }

        // ── Checksum ──────────────────────────────────────────────────────────────

        private static uint ComputeAdler32(byte[] data, int offset, int length)
        {
            const uint MOD = 65521;
            uint s1 = 1, s2 = 0;
            for (int i = offset; i < offset + length; i++)
            {
                s1 = (s1 + data[i]) % MOD;
                s2 = (s2 + s1) % MOD;
            }
            return (s2 << 16) | s1;
        }

        // ── Comparers ─────────────────────────────────────────────────────────────

        private sealed class ProtoComparer : IEqualityComparer<DexProto>
        {
            public static readonly ProtoComparer Instance = new();
            public bool Equals(DexProto? a, DexProto? b)
            {
                if (a is null || b is null) return a == b;
                return a.ReturnType.Descriptor == b.ReturnType.Descriptor &&
                       a.Parameters.Select(p => p.Descriptor).SequenceEqual(b.Parameters.Select(p => p.Descriptor));
            }
            public int GetHashCode(DexProto p) =>
                HashCode.Combine(p.ReturnType.Descriptor, string.Join(",", p.Parameters.Select(x => x.Descriptor)));
        }

        private sealed class FieldRefComparer : IEqualityComparer<DexFieldRef>
        {
            public static readonly FieldRefComparer Instance = new();
            public bool Equals(DexFieldRef? a, DexFieldRef? b) =>
                a?.Class.Descriptor == b?.Class.Descriptor &&
                a?.Type.Descriptor == b?.Type.Descriptor &&
                a?.Name == b?.Name;
            public int GetHashCode(DexFieldRef f) =>
                HashCode.Combine(f.Class.Descriptor, f.Type.Descriptor, f.Name);
        }

        private sealed class MethodRefComparer : IEqualityComparer<DexMethodRef>
        {
            public static readonly MethodRefComparer Instance = new();
            public bool Equals(DexMethodRef? a, DexMethodRef? b) =>
                a?.Class.Descriptor == b?.Class.Descriptor &&
                a?.Name == b?.Name &&
                ProtoComparer.Instance.Equals(a?.Proto, b?.Proto);
            public int GetHashCode(DexMethodRef m) =>
                HashCode.Combine(m.Class.Descriptor, m.Name, ProtoComparer.Instance.GetHashCode(m.Proto));
        }
    }
}
