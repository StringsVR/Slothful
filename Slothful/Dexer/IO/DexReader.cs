using Slothful.Common;
using Slothful.Common.IO;
using Slothful.Dexer.Models.Class;
using Slothful.Dexer.Models.Code;
using Slothful.Dexer.Models.Codes;
using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.IO
{
    /// <summary>
    /// Parses a DEX binary stream into a <see cref="DexFile"/> object graph.
    /// </summary>
    internal sealed class DexReader
    {
        private BinaryReaderEx _r = null!;
        private DexFile _dex = null!;

        // ── Entry point ───────────────────────────────────────────────────────────

        public DexFile Read(Stream stream)
        {
            stream = Guard.NotNull(stream, nameof(stream));
            Guard.Condition(stream.CanSeek, "The DEX reader requires a seekable stream.", nameof(stream));
            _dex = new DexFile();

            // Peek at the magic to detect reverse-endian
            using var probe = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            var magic = probe.ReadBytes(4);
            if (magic.Length != 4 || magic[0] != 0x64 || magic[1] != 0x65 || magic[2] != 0x78 || magic[3] != 0x0A)
                throw new InvalidDataException("Input is not a DEX file.");

            stream.Seek(8, SeekOrigin.Begin); // skip magic + version
            uint endianTag = probe.ReadUInt32();
            stream.Seek(0, SeekOrigin.Begin);

            bool reverseEndian = endianTag == DexConstants.ReverseEndian;
            _r = new BinaryReaderEx(stream, reverseEndian);

            ReadHeader();
            ReadStringPool();
            ReadTypePool();
            ReadProtoPool();
            ReadFieldRefs();
            ReadMethodRefs();
            ReadClassDefs();

            return _dex;
        }

        // ── Header ────────────────────────────────────────────────────────────────

        private void ReadHeader()
        {
            var h = _dex.Header;
            h.Magic = _r.ReadBytes(4);
            if (h.Magic.Length != 4 || h.Magic[0] != 0x64 || h.Magic[1] != 0x65 || h.Magic[2] != 0x78 || h.Magic[3] != 0x0A)
                throw new InvalidDataException("Input is not a DEX file.");
            h.Version = new string(_r.ReadChars(4));
            h.Checksum = _r.ReadUInt32();
            h.Sha1Signature = _r.ReadBytes(20);
            h.FileSize = _r.ReadUInt32();
            h.HeaderSize = _r.ReadUInt32();
            if (h.HeaderSize != DexConstants.HeaderSize)
                throw new InvalidDataException($"Unexpected DEX header size: {h.HeaderSize}.");
            h.EndianTag = _r.ReadUInt32();
            h.LinkSize = _r.ReadUInt32();
            h.LinkOff = _r.ReadUInt32();
            h.MapOff = _r.ReadUInt32();
            h.StringIdsSize = _r.ReadUInt32();
            h.StringIdsOff = _r.ReadUInt32();
            h.TypeIdsSize = _r.ReadUInt32();
            h.TypeIdsOff = _r.ReadUInt32();
            h.ProtoIdsSize = _r.ReadUInt32();
            h.ProtoIdsOff = _r.ReadUInt32();
            h.FieldIdsSize = _r.ReadUInt32();
            h.FieldIdsOff = _r.ReadUInt32();
            h.MethodIdsSize = _r.ReadUInt32();
            h.MethodIdsOff = _r.ReadUInt32();
            h.ClassDefsSize = _r.ReadUInt32();
            h.ClassDefsOff = _r.ReadUInt32();
            h.DataSize = _r.ReadUInt32();
            h.DataOff = _r.ReadUInt32();
            _dex.Version = h.Version.TrimEnd('\0');
        }

        // ── String pool ───────────────────────────────────────────────────────────

        private void ReadStringPool()
        {
            var h = _dex.Header;
            _r.Seek(h.StringIdsOff);
            Guard.Condition(h.StringIdsSize <= (uint)int.MaxValue, "String id table is too large to fit in memory.");
            var offsets = new uint[(int)h.StringIdsSize];
            for (int i = 0; i < offsets.Length; i++)
                offsets[i] = _r.ReadUInt32();

            foreach (var off in offsets)
            {
                _r.Seek(off);
                _dex.StringPool.Add(new DexString(_r.ReadMutf8()));
            }
        }

        // ── Type pool ────────────────────────────────────────────────────────────

        private void ReadTypePool()
        {
            var h = _dex.Header;
            _r.Seek(h.TypeIdsOff);
            for (int i = 0; i < h.TypeIdsSize; i++)
            {
                uint idx = _r.ReadUInt32();
                _dex.TypePool.Add(new DexType(_dex.StringPool[(int)idx].Value));
            }
        }

        // ── Proto pool ────────────────────────────────────────────────────────────

        private void ReadProtoPool()
        {
            var h = _dex.Header;
            _r.Seek(h.ProtoIdsOff);

            Guard.Condition(h.ProtoIdsSize <= (uint)int.MaxValue, "Proto id table is too large to fit in memory.");
            var entries = new (uint shorty, uint returnType, uint parametersOff)[(int)h.ProtoIdsSize];
            for (int i = 0; i < h.ProtoIdsSize; i++)
                entries[i] = (_r.ReadUInt32(), _r.ReadUInt32(), _r.ReadUInt32());

            foreach (var (shorty, returnType, parametersOff) in entries)
            {
                var proto = new DexProto
                {
                    ShortyDescriptor = _dex.StringPool[(int)shorty].Value,
                    ReturnType = _dex.TypePool[(int)returnType],
                };

                if (parametersOff != 0)
                {
                    _r.Seek(parametersOff);
                    uint count = _r.ReadUInt32();
                    for (int p = 0; p < count; p++)
                        proto.Parameters.Add(_dex.TypePool[_r.ReadUInt16()]);
                }

                _dex.ProtoPool.Add(proto);
            }
        }

        // ── Field refs ────────────────────────────────────────────────────────────

        private void ReadFieldRefs()
        {
            var h = _dex.Header;
            _r.Seek(h.FieldIdsOff);
            for (int i = 0; i < h.FieldIdsSize; i++)
            {
                ushort classIdx = _r.ReadUInt16();
                ushort typeIdx = _r.ReadUInt16();
                uint nameIdx = _r.ReadUInt32();
                _dex.FieldRefPool.Add(new DexFieldRef
                {
                    Class = _dex.TypePool[classIdx],
                    Type = _dex.TypePool[typeIdx],
                    Name = _dex.StringPool[(int)nameIdx].Value,
                });
            }
        }

        // ── Method refs ───────────────────────────────────────────────────────────

        private void ReadMethodRefs()
        {
            var h = _dex.Header;
            _r.Seek(h.MethodIdsOff);
            for (int i = 0; i < h.MethodIdsSize; i++)
            {
                ushort classIdx = _r.ReadUInt16();
                ushort protoIdx = _r.ReadUInt16();
                uint nameIdx = _r.ReadUInt32();
                _dex.MethodRefPool.Add(new DexMethodRef
                {
                    Class = _dex.TypePool[classIdx],
                    Proto = _dex.ProtoPool[protoIdx],
                    Name = _dex.StringPool[(int)nameIdx].Value,
                });
            }
        }

        // ── Class defs ────────────────────────────────────────────────────────────

        private void ReadClassDefs()
        {
            var h = _dex.Header;
            _r.Seek(h.ClassDefsOff);

            Guard.Condition(h.ClassDefsSize <= (uint)int.MaxValue, "Class definition table is too large to fit in memory.");
            var defs = new (uint classIdx, uint accessFlags, uint superclassIdx,
                uint interfacesOff, uint sourceFileIdx, uint annotationsOff,
                uint classDataOff, uint staticValuesOff)[(int)h.ClassDefsSize];

            for (int i = 0; i < h.ClassDefsSize; i++)
                defs[i] = (_r.ReadUInt32(), _r.ReadUInt32(), _r.ReadUInt32(),
                           _r.ReadUInt32(), _r.ReadUInt32(), _r.ReadUInt32(),
                           _r.ReadUInt32(), _r.ReadUInt32());

            foreach (var def in defs)
            {
                var cls = new DexClass
                {
                    Type = _dex.TypePool[(int)def.classIdx],
                    AccessFlags = (AccessFlags)def.accessFlags,
                    SuperClass = def.superclassIdx == DexConstants.NoIndex
                                  ? null
                                  : _dex.TypePool[(int)def.superclassIdx],
                    SourceFile = def.sourceFileIdx == DexConstants.NoIndex
                                  ? null
                                  : _dex.StringPool[(int)def.sourceFileIdx].Value,
                };

                if (def.interfacesOff != 0)
                {
                    _r.Seek(def.interfacesOff);
                    uint count = _r.ReadUInt32();
                    for (int i = 0; i < count; i++)
                        cls.Interfaces.Add(_dex.TypePool[_r.ReadUInt16()]);
                }

                if (def.classDataOff != 0)
                    ReadClassData(cls, def.classDataOff, def.staticValuesOff);

                if (def.annotationsOff != 0)
                    ReadAnnotationDirectory(cls, def.annotationsOff);

                _dex.Classes.Add(cls);
            }
        }

        // ── Class data ───────────────────────────────────────────────────────────

        private void ReadClassData(DexClass cls, uint offset, uint staticValuesOff)
        {
            _r.Seek(offset);

            uint staticFieldsSize = _r.ReadULeb128();
            uint instanceFieldsSize = _r.ReadULeb128();
            uint directMethodsSize = _r.ReadULeb128();
            uint virtualMethodsSize = _r.ReadULeb128();

            // Read encoded fields (index deltas)
            int fieldIdx = 0;
            for (int i = 0; i < staticFieldsSize; i++)
            {
                fieldIdx += (int)_r.ReadULeb128();
                var flags = (AccessFlags)_r.ReadULeb128();
                var fref = _dex.FieldRefPool[fieldIdx];
                cls.StaticFields.Add(new DexField
                {
                    Name = fref.Name,
                    Type = fref.Type,
                    AccessFlags = flags,
                });
            }

            // Read static initializers
            if (staticValuesOff != 0)
            {
                _r.Seek(staticValuesOff);
                uint count = _r.ReadULeb128();
                for (int i = 0; i < count && i < cls.StaticFields.Count; i++)
                    cls.StaticFields[i].InitialValue = ReadEncodedValue();
            }

            // Re-seek to where we left off in class_data (static vals may have moved the cursor)
            _r.Seek(offset);
            _r.ReadULeb128(); // staticFieldsSize
            _r.ReadULeb128(); // instanceFieldsSize
            _r.ReadULeb128(); // directMethodsSize
            _r.ReadULeb128(); // virtualMethodsSize
            fieldIdx = 0;
            for (int i = 0; i < staticFieldsSize; i++) { _r.ReadULeb128(); _r.ReadULeb128(); fieldIdx++; }

            // Instance fields
            int instIdx = 0;
            for (int i = 0; i < instanceFieldsSize; i++)
            {
                instIdx += (int)_r.ReadULeb128();
                var flags = (AccessFlags)_r.ReadULeb128();
                var fref = _dex.FieldRefPool[instIdx];
                cls.InstanceFields.Add(new DexField
                {
                    Name = fref.Name,
                    Type = fref.Type,
                    AccessFlags = flags,
                });
            }

            // Direct methods
            int methodIdx = 0;
            for (int i = 0; i < directMethodsSize; i++)
            {
                methodIdx += (int)_r.ReadULeb128();
                var method = ReadEncodedMethod(methodIdx);
                cls.DirectMethods.Add(method);
            }

            // Virtual methods
            methodIdx = 0;
            for (int i = 0; i < virtualMethodsSize; i++)
            {
                methodIdx += (int)_r.ReadULeb128();
                var method = ReadEncodedMethod(methodIdx);
                cls.VirtualMethods.Add(method);
            }
        }

        private DexMethod ReadEncodedMethod(int methodIdx)
        {
            var flags = (AccessFlags)_r.ReadULeb128();
            uint codeOff = _r.ReadULeb128();

            var mref = _dex.MethodRefPool[methodIdx];
            var method = new DexMethod
            {
                Name = mref.Name,
                Proto = mref.Proto,
                AccessFlags = flags,
            };

            if (codeOff != 0)
            {
                long savedPos = _r.Position;
                _r.Seek(codeOff);
                method.Code = ReadCodeItem();
                _r.Seek(savedPos);
            }

            return method;
        }

        // ── Code item ─────────────────────────────────────────────────────────────

        private DexCode ReadCodeItem()
        {
            var code = new DexCode
            {
                RegistersSize = _r.ReadUInt16(),
                InsSize = _r.ReadUInt16(),
                OutsSize = _r.ReadUInt16(),
            };
            ushort triesSize = _r.ReadUInt16();
            code.DebugInfoOff = _r.ReadUInt32();
            uint insnsSize = _r.ReadUInt32();

            Guard.Condition(insnsSize <= (uint)int.MaxValue, "Instruction array is too large to fit in memory.");
            code.Insns = new ushort[(int)insnsSize];
            for (int i = 0; i < insnsSize; i++)
                code.Insns[i] = _r.ReadUInt16();

            // Decode instructions
            code.Instructions = DecodeInstructions(code.Insns);

            // Padding
            if (triesSize > 0 && (insnsSize & 1) != 0)
                _r.ReadUInt16();

            // Try blocks
            if (triesSize > 0)
            {
                Guard.Condition(triesSize <= (uint)int.MaxValue, "Try block count is too large to fit in memory.");
                var tries = new (uint startAddr, ushort insnCount, ushort handlerOff)[triesSize];
                for (int i = 0; i < triesSize; i++)
                    tries[i] = (_r.ReadUInt32(), _r.ReadUInt16(), _r.ReadUInt16());

                long handlerBase = _r.Position;
                uint handlerListSize = _r.ReadULeb128();

                for (int i = 0; i < triesSize; i++)
                {
                    _r.Seek(handlerBase + tries[i].handlerOff);
                    var tryBlock = new DexTryBlock
                    {
                        StartAddr = tries[i].startAddr,
                        InsnCount = tries[i].insnCount,
                    };

                    int handlersCount = _r.ReadSLeb128();
                    bool hasCatchAll = handlersCount <= 0;
                    int absCount = Math.Abs(handlersCount);

                    for (int h = 0; h < absCount; h++)
                    {
                        uint typeIdx = _r.ReadULeb128();
                        uint addr = _r.ReadULeb128();
                        tryBlock.Handlers.Add(new DexCatchHandler
                        {
                            ExceptionType = _dex.TypePool[(int)typeIdx],
                            HandlerAddr = addr,
                        });
                    }

                    if (hasCatchAll)
                        tryBlock.CatchAllAddr = _r.ReadULeb128();

                    code.TryBlocks.Add(tryBlock);
                }
            }

            return code;
        }

        // ── Instruction decoder (basic) ───────────────────────────────────────────

        private static List<DexInstruction> DecodeInstructions(ushort[] insns)
        {
            var list = new List<DexInstruction>();
            int i = 0;
            while (i < insns.Length)
            {
                var op = (Opcode)(insns[i] & 0xFF);
                int width = GetInstructionWidth(op, insns, i);

                // width must be >= 1 and must not run past the array end
                width = Math.Clamp(width, 1, insns.Length - i);

                var words = insns[i..(i + width)];
                list.Add(new DexInstruction { Opcode = op, Words = words, Offset = (uint)i });
                i += width;
            }
            return list;
        }

        private static int GetInstructionWidth(Opcode op, ushort[] insns, int pos)
        {
            // ── Nop / pseudo-instruction payloads ────────────────────────────────
            // The high byte of the first code unit identifies the payload type.
            if (op == Opcode.Nop && pos < insns.Length)
            {
                int pseudoType = insns[pos] >> 8;
                int remaining = insns.Length - pos; // absolute upper bound

                if (pseudoType == 0x01) // packed-switch-payload
                {
                    // Layout: ident(1) | size(1) | first_key(2) | targets[size]
                    // Total code units = 4 + size
                    int size = pos + 1 < insns.Length ? insns[pos + 1] : 0;
                    long raw = 4L + size;
                    return (int)Math.Min(raw, remaining);
                }

                if (pseudoType == 0x02) // sparse-switch-payload
                {
                    // Layout: ident(1) | size(1) | keys[size] | targets[size]
                    // Total code units = 2 + size * 2
                    int size = pos + 1 < insns.Length ? insns[pos + 1] : 0;
                    long raw = 2L + (long)size * 2;
                    return (int)Math.Min(raw, remaining);
                }

                if (pseudoType == 0x03) // fill-array-data-payload
                {
                    // Layout: ident(1) | element_width(1) | size(2) | data
                    // data length in code units = ceil(element_width * size / 2)
                    // Total code units = 4 + ceil(element_width * size / 2)
                    long elemWidth = pos + 1 < insns.Length ? insns[pos + 1] : 0;
                    long size = pos + 3 < insns.Length
                        ? (uint)(insns[pos + 2] | (insns[pos + 3] << 16))
                        : 0;
                    long raw = 4L + (elemWidth * size + 1L) / 2L;
                    return (int)Math.Min(raw, remaining);
                }

                return 1; // plain nop
            }

            // ── Normal opcodes (widths from the Dalvik bytecode spec) ─────────────
            return op switch
            {
                // 2-code-unit instructions
                Opcode.MoveFrom16 or Opcode.MoveWideFrom16 or Opcode.MoveObjectFrom16
                or Opcode.Const16 or Opcode.ConstWide16 or Opcode.ConstHigh16
                or Opcode.ConstWideHigh16 or Opcode.ConstString or Opcode.ConstClass
                or Opcode.CheckCast or Opcode.NewInstance or Opcode.NewArray
                or Opcode.Goto16
                or Opcode.IfEq or Opcode.IfNe or Opcode.IfLt
                or Opcode.IfGe or Opcode.IfGt or Opcode.IfLe
                or Opcode.IfEqz or Opcode.IfNez or Opcode.IfLtz
                or Opcode.IfGez or Opcode.IfGtz or Opcode.IfLez
                or Opcode.ArrayLength
                or Opcode.MonitorEnter or Opcode.MonitorExit
                or Opcode.InstanceOf
                or Opcode.Iget or Opcode.IgetWide or Opcode.IgetObject
                or Opcode.IgetBoolean or Opcode.IgetByte or Opcode.IgetChar or Opcode.IgetShort
                or Opcode.Iput or Opcode.IputWide or Opcode.IputObject
                or Opcode.IputBoolean or Opcode.IputByte or Opcode.IputChar or Opcode.IputShort
                or Opcode.Sget or Opcode.SgetWide or Opcode.SgetObject
                or Opcode.SgetBoolean or Opcode.SgetByte or Opcode.SgetChar or Opcode.SgetShort
                or Opcode.Sput or Opcode.SputWide or Opcode.SputObject
                or Opcode.SputBoolean or Opcode.SputByte or Opcode.SputChar or Opcode.SputShort
                or Opcode.AddInt or Opcode.SubInt or Opcode.MulInt or Opcode.DivInt
                or Opcode.RemInt or Opcode.AndInt or Opcode.OrInt or Opcode.XorInt
                    => 2,

                // 3-code-unit instructions
                Opcode.Move16 or Opcode.MoveWide16 or Opcode.MoveObject16
                or Opcode.Const or Opcode.ConstWide32 or Opcode.ConstStringJumbo
                or Opcode.Goto32
                or Opcode.InvokeVirtual or Opcode.InvokeSuper or Opcode.InvokeDirect
                or Opcode.InvokeStatic or Opcode.InvokeInterface
                    => 3,

                // 5-code-unit instruction (51l — const-wide)
                Opcode.ConstWide => 5,

                // All other opcodes are single-code-unit (10x, 10t, 11x, 11n, 12x …)
                _ => 1,
            };
        }

        // ── Annotations ───────────────────────────────────────────────────────────

        private void ReadAnnotationDirectory(DexClass cls, uint offset)
        {
            _r.Seek(offset);
            uint classAnnotationsOff = _r.ReadUInt32();
            uint fieldCount = _r.ReadUInt32();
            uint methodCount = _r.ReadUInt32();
            uint paramCount = _r.ReadUInt32();

            if (classAnnotationsOff != 0)
                cls.Annotations.AddRange(ReadAnnotationSet(classAnnotationsOff));

            // Field annotations
            for (int i = 0; i < fieldCount; i++)
            {
                uint fieldIdx = _r.ReadUInt32();
                uint annOff = _r.ReadUInt32();
                if (fieldIdx < cls.AllFields.Count())
                {
                    var field = cls.AllFields.ElementAt((int)fieldIdx);
                    long saved = _r.Position;
                    field.Annotations.AddRange(ReadAnnotationSet(annOff));
                    _r.Seek(saved);
                }
            }

            // Method annotations
            for (int i = 0; i < methodCount; i++)
            {
                uint methodIdx = _r.ReadUInt32();
                uint annOff = _r.ReadUInt32();
                if (methodIdx < cls.AllMethods.Count())
                {
                    var method = cls.AllMethods.ElementAt((int)methodIdx);
                    long saved = _r.Position;
                    method.Annotations.AddRange(ReadAnnotationSet(annOff));
                    _r.Seek(saved);
                }
            }
        }

        private List<DexAnnotation> ReadAnnotationSet(uint offset)
        {
            var result = new List<DexAnnotation>();
            _r.Seek(offset);
            uint size = _r.ReadUInt32();
            Guard.Condition(size <= (uint)int.MaxValue, "Annotation set is too large to fit in memory.");
            var offsets = new uint[(int)size];
            for (int i = 0; i < size; i++)
                offsets[i] = _r.ReadUInt32();

            foreach (var off in offsets)
            {
                _r.Seek(off);
                _r.ReadByte(); // visibility
                result.Add(ReadEncodedAnnotation());
            }
            return result;
        }

        private DexAnnotation ReadEncodedAnnotation()
        {
            uint typeIdx = _r.ReadULeb128();
            uint elemCount = _r.ReadULeb128();
            var ann = new DexAnnotation { Type = _dex.TypePool[(int)typeIdx] };
            for (int i = 0; i < elemCount; i++)
            {
                uint nameIdx = _r.ReadULeb128();
                ann.Elements.Add(new DexAnnotationElement
                {
                    Name = _dex.StringPool[(int)nameIdx].Value,
                    Value = ReadEncodedValue(),
                });
            }
            return ann;
        }

        private DexEncodedValue ReadEncodedValue()
        {
            byte header = _r.ReadByte();
            var type = (EncodedValueType)(header & 0x1F);
            int arg = (header >> 5) & 0x07;

            return type switch
            {
                EncodedValueType.Byte => new DexEncodedValue { ValueType = type, Value = (sbyte)_r.ReadByte() },
                EncodedValueType.Short => new DexEncodedValue { ValueType = type, Value = ReadSigned(arg + 1) },
                EncodedValueType.Char => new DexEncodedValue { ValueType = type, Value = (char)ReadUnsigned(arg + 1) },
                EncodedValueType.Int => new DexEncodedValue { ValueType = type, Value = (int)ReadSigned(arg + 1) },
                EncodedValueType.Long => new DexEncodedValue { ValueType = type, Value = ReadSigned64(arg + 1) },
                EncodedValueType.Float => new DexEncodedValue { ValueType = type, Value = BitConverter.Int32BitsToSingle((int)ReadUnsigned(arg + 1) << ((3 - arg) * 8)) },
                EncodedValueType.Double => new DexEncodedValue { ValueType = type, Value = BitConverter.Int64BitsToDouble(ReadSigned64(arg + 1) << ((7 - arg) * 8)) },
                EncodedValueType.String => new DexEncodedValue { ValueType = type, Value = _dex.StringPool[(int)ReadUnsigned(arg + 1)].Value },
                EncodedValueType.Type => new DexEncodedValue { ValueType = type, Value = _dex.TypePool[(int)ReadUnsigned(arg + 1)] },
                EncodedValueType.Boolean => new DexEncodedValue { ValueType = type, Value = arg != 0 },
                EncodedValueType.Null => DexEncodedValue.Null(),
                EncodedValueType.Array => ReadEncodedArray(),
                EncodedValueType.Annotation => new DexEncodedValue { ValueType = type, Value = ReadEncodedAnnotation() },
                _ => new DexEncodedValue { ValueType = type, Value = ReadUnsigned(arg + 1) },
            };
        }

        private DexEncodedValue ReadEncodedArray()
        {
            uint count = _r.ReadULeb128();
            var arr = new List<DexEncodedValue>((int)count);
            for (int i = 0; i < count; i++)
                arr.Add(ReadEncodedValue());
            return new DexEncodedValue { ValueType = EncodedValueType.Array, Value = arr };
        }

        private long ReadSigned(int byteCount)
        {
            long result = 0;
            for (int i = 0; i < byteCount; i++)
                result |= (long)_r.ReadByte() << (i * 8);
            // sign-extend
            int shift = (8 - byteCount) * 8;
            return (result << shift) >> shift;
        }

        private long ReadSigned64(int byteCount) => ReadSigned(byteCount);

        private ulong ReadUnsigned(int byteCount)
        {
            ulong result = 0;
            for (int i = 0; i < byteCount; i++)
                result |= (ulong)_r.ReadByte() << (i * 8);
            return result;
        }
    }
}
