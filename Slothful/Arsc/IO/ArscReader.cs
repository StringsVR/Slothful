using Slothful.Arsc.Chunks;
using Slothful.Arsc.Models;
using Slothful.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.IO
{
    /// <summary>
    /// Reads an Android .arsc resource table from a stream or byte array.
    /// </summary>
    public sealed class ArscReader
    {
        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>Parses an .arsc file from a byte array.</summary>
        public static ResourceTable Read(byte[] data)
        {
            using var ms = new MemoryStream(Guard.NotNull(data, nameof(data)));
            return Read(ms);
        }

        /// <summary>Parses an .arsc file from the given stream.</summary>
        public static ResourceTable Read(Stream stream)
        {
            stream = Guard.NotNull(stream, nameof(stream));
            Guard.Condition(stream.CanSeek, "The .arsc reader requires a seekable stream.", nameof(stream));
            using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            var reader = new ArscReader(r);
            return reader.ParseTable();
        }

        // ------------------------------------------------------------------ //
        //  Private state
        // ------------------------------------------------------------------ //

        private readonly BinaryReader _r;

        private ArscReader(BinaryReader r) => _r = r;

        // ------------------------------------------------------------------ //
        //  Top-level table
        // ------------------------------------------------------------------ //

        private ResourceTable ParseTable()
        {
            var (type, _, _) = ReadChunkHeader();
            if (type != ChunkType.Table)
                throw new InvalidDataException($"Expected RES_TABLE_TYPE (0x0002), got 0x{(ushort)type:X4}");

            var table = new ResourceTable();
            uint packageCount = _r.ReadUInt32();

            // Global string pool
            table.GlobalStringPool = ParseStringPool();

            // Packages
            for (int i = 0; i < packageCount; i++)
                table.Packages.Add(ParsePackage(table));

            return table;
        }

        // ------------------------------------------------------------------ //
        //  String pool
        // ------------------------------------------------------------------ //

        private StringPool ParseStringPool()
        {
            long chunkStart = _r.BaseStream.Position;
            var (type, headerSize, chunkSize) = ReadChunkHeader();
            if (type != ChunkType.StringPool)
                throw new InvalidDataException($"Expected StringPool, got {type}");

            uint stringCount = _r.ReadUInt32();
            uint styleCount = _r.ReadUInt32();
            if (stringCount > (uint)int.MaxValue || styleCount > (uint)int.MaxValue)
                throw new InvalidDataException("String pool is too large to fit in memory.");
            var flags = (StringPoolFlags)_r.ReadUInt32();
            uint stringsStart = _r.ReadUInt32();
            uint stylesStart = _r.ReadUInt32();

            // Read string offsets
            Guard.Condition(stringCount <= (uint)int.MaxValue, "String pool is too large to fit in memory.");
            var stringOffsets = new uint[(int)stringCount];
            for (int i = 0; i < stringCount; i++)
                stringOffsets[i] = _r.ReadUInt32();

            // Read style offsets (skip)
            var styleOffsets = new uint[(int)styleCount];
            for (int i = 0; i < styleCount; i++)
                styleOffsets[i] = _r.ReadUInt32();

            bool isUtf8 = (flags & StringPoolFlags.Utf8) != 0;
            long stringsBase = chunkStart + stringsStart;

            var pool = new StringPool { Flags = flags };

            for (int i = 0; i < stringCount; i++)
            {
                _r.BaseStream.Seek(stringsBase + stringOffsets[i], SeekOrigin.Begin);
                pool.Strings.Add(isUtf8 ? ReadUtf8String() : ReadUtf16String());
            }

            // Seek past entire chunk
            _r.BaseStream.Seek(chunkStart + chunkSize, SeekOrigin.Begin);
            return pool;
        }

        private string ReadUtf8String()
        {
            // Character length (decoded)
            int charLen = ReadUtf8Len();
            // Byte length
            int byteLen = ReadUtf8Len();
            var bytes = _r.ReadBytes(byteLen);
            return System.Text.Encoding.UTF8.GetString(bytes);
        }

        private int ReadUtf8Len()
        {
            int len = _r.ReadByte();
            if ((len & 0x80) != 0)
                len = ((len & 0x7F) << 8) | _r.ReadByte();
            return len;
        }

        private string ReadUtf16String()
        {
            int charLen = _r.ReadUInt16();
            if ((charLen & 0x8000) != 0)
                charLen = ((charLen & 0x7FFF) << 16) | _r.ReadUInt16();
            var bytes = _r.ReadBytes(charLen * 2);
            return System.Text.Encoding.Unicode.GetString(bytes);
        }

        // ------------------------------------------------------------------ //
        //  Package
        // ------------------------------------------------------------------ //

        private ResourcePackage ParsePackage(ResourceTable table)
        {
            long chunkStart = _r.BaseStream.Position;
            var (type, headerSize, chunkSize) = ReadChunkHeader();
            if (type != ChunkType.TablePackage)
                throw new InvalidDataException($"Expected TablePackage, got {type}");

            uint id = _r.ReadUInt32();
            // Package name: 256 bytes (128 UTF-16 chars)
            var nameBytes = _r.ReadBytes(256);
            string name = System.Text.Encoding.Unicode.GetString(nameBytes).TrimEnd('\0');

            uint typeStringsOffset = _r.ReadUInt32();
            uint lastPublicType = _r.ReadUInt32();
            uint keyStringsOffset = _r.ReadUInt32();
            uint lastPublicKey = _r.ReadUInt32();
            uint typeIdOffset = _r.ReadUInt32();

            var pkg = new ResourcePackage { Id = id, Name = name };

            // Seek to the type string pool
            if (typeStringsOffset > 0)
            {
                _r.BaseStream.Seek(chunkStart + typeStringsOffset, SeekOrigin.Begin);
                pkg.TypeStringPool = ParseStringPool();
            }

            // Seek to the key string pool
            if (keyStringsOffset > 0)
            {
                _r.BaseStream.Seek(chunkStart + keyStringsOffset, SeekOrigin.Begin);
                pkg.KeyStringPool = ParseStringPool();
            }

            // Parse type spec and type chunks until end of package
            long packageEnd = chunkStart + chunkSize;

            // Collect all TypeSpec and Type chunks
            var specs = new Dictionary<byte, List<uint>>();   // typeId -> specFlags
            var typeConfigs = new Dictionary<byte, ResourceType>(); // typeId -> ResourceType

            while (_r.BaseStream.Position < packageEnd - 2)
            {
                long pos = _r.BaseStream.Position;
                if (pos + 8 > packageEnd) break;

                ushort nextType = _r.ReadUInt16();
                _r.BaseStream.Seek(-2, SeekOrigin.Current);

                switch ((ChunkType)nextType)
                {
                    case ChunkType.TableTypeSpec:
                        ParseTypeSpec(pkg, specs, typeConfigs);
                        break;

                    case ChunkType.TableType:
                        ParseTypeConfig(pkg, specs, typeConfigs, table);
                        break;

                    default:
                        // Skip unknown chunk
                        _r.ReadUInt16(); // type
                        ushort hdr = _r.ReadUInt16();
                        uint sz = _r.ReadUInt32();
                        if (sz > 8)
                            _r.BaseStream.Seek(sz - 8, SeekOrigin.Current);
                        break;
                }
            }

            // Attach collected types to package
            foreach (var rt in typeConfigs.Values.OrderBy(t => t.Id))
                pkg.Types.Add(rt);

            _r.BaseStream.Seek(packageEnd, SeekOrigin.Begin);
            return pkg;
        }

        // ------------------------------------------------------------------ //
        //  TypeSpec
        // ------------------------------------------------------------------ //

        private void ParseTypeSpec(
            ResourcePackage pkg,
            Dictionary<byte, List<uint>> specs,
            Dictionary<byte, ResourceType> typeConfigs)
        {
            long start = _r.BaseStream.Position;
            var (_, headerSize, chunkSize) = ReadChunkHeader();

            byte typeId = _r.ReadByte();
            byte res0 = _r.ReadByte();
            ushort res1 = _r.ReadUInt16();
            uint entryCount = _r.ReadUInt32();

            var flags = new List<uint>((int)entryCount);
            for (int i = 0; i < entryCount; i++)
                flags.Add(_r.ReadUInt32());

            specs[typeId] = flags;

            EnsureType(pkg, typeId, typeConfigs);
            typeConfigs[typeId].SpecFlags.Clear();
            typeConfigs[typeId].SpecFlags.AddRange(flags);

            _r.BaseStream.Seek(start + chunkSize, SeekOrigin.Begin);
        }

        // ------------------------------------------------------------------ //
        //  TypeConfig (ResTable_type)
        // ------------------------------------------------------------------ //

        private void ParseTypeConfig(
            ResourcePackage pkg,
            Dictionary<byte, List<uint>> specs,
            Dictionary<byte, ResourceType> typeConfigs,
            ResourceTable table)
        {
            long start = _r.BaseStream.Position;
            var (_, headerSize, chunkSize) = ReadChunkHeader();

            byte typeId = _r.ReadByte();
            byte flags = _r.ReadByte();
            ushort reserved = _r.ReadUInt16();
            uint entryCount = _r.ReadUInt32();
            uint entriesStart = _r.ReadUInt32();

            // Config
            var config = ParseResConfig();

            // Entry offsets
            long offsetsBase = _r.BaseStream.Position;
            Guard.Condition(entryCount <= (uint)int.MaxValue, "Type configuration contains too many entries.");
            var offsets = new uint[(int)entryCount];
            for (int i = 0; i < entryCount; i++)
                offsets[i] = _r.ReadUInt32();

            long entriesBase = start + entriesStart;

            EnsureType(pkg, typeId, typeConfigs);
            var rt = typeConfigs[typeId];
            var cfg = new ResourceTypeConfig { Config = config };

            for (int i = 0; i < entryCount; i++)
            {
                if (offsets[i] == 0xFFFFFFFF)
                {
                    cfg.Entries.Add(null);
                    continue;
                }

                _r.BaseStream.Seek(entriesBase + offsets[i], SeekOrigin.Begin);
                cfg.Entries.Add(ParseEntry(pkg, table));
            }

            rt.Configs.Add(cfg);
            _r.BaseStream.Seek(start + chunkSize, SeekOrigin.Begin);
        }

        // ------------------------------------------------------------------ //
        //  ResConfig
        // ------------------------------------------------------------------ //

        private ResConfig ParseResConfig()
        {
            long configStart = _r.BaseStream.Position;
            uint configSize = _r.ReadUInt32();
            if (configSize < 4)
                throw new InvalidDataException("Resource configuration block is smaller than its size field.");

            // Read the full raw bytes for round-trip fidelity
            long after = _r.BaseStream.Position;
            byte[] raw = new byte[(int)configSize - 4];
            _r.Read(raw, 0, raw.Length);
            _r.BaseStream.Seek(after, SeekOrigin.Begin);

            var c = new ResConfig { Size = configSize, RawBytes = raw };

            if (configSize >= 8)
            {
                // Mobile country code / mobile network code
                _r.ReadUInt16(); // mcc
                _r.ReadUInt16(); // mnc
            }
            if (configSize >= 12)
            {
                byte l0 = _r.ReadByte(), l1 = _r.ReadByte();
                byte r0 = _r.ReadByte(), r1 = _r.ReadByte();
                if (l0 != 0) c.Language = l0 == '\x00' ? "" : new string(new[] { (char)l0, (char)l1 }).TrimEnd('\0');
                if (r0 != 0) c.Region = r0 == '\x00' ? "" : new string(new[] { (char)r0, (char)r1 }).TrimEnd('\0');
            }
            if (configSize >= 13)
                c.Orientation = (Orientation)_r.ReadByte();
            if (configSize >= 14)
                c.Touchscreen = (Touchscreen)_r.ReadByte();
            if (configSize >= 16)
                c.Density = _r.ReadUInt16();
            if (configSize >= 17)
                c.Keyboard = _r.ReadByte();
            if (configSize >= 18)
                c.Navigation = _r.ReadByte();
            if (configSize >= 19)
                c.InputFlags = _r.ReadByte();
            if (configSize >= 20)
                _r.ReadByte(); // inputPad0

            // Seek to end of config
            _r.BaseStream.Seek(configStart + configSize, SeekOrigin.Begin);
            return c;
        }

        // ------------------------------------------------------------------ //
        //  Entry parsing
        // ------------------------------------------------------------------ //

        private ResourceEntry ParseEntry(ResourcePackage pkg, ResourceTable table)
        {
            _ = Guard.NotNull(pkg, nameof(pkg));
            _ = Guard.NotNull(table, nameof(table));
            ushort size = _r.ReadUInt16();
            var flags = (EntryFlags)_r.ReadUInt16();
            uint key = _r.ReadUInt32();

            var entry = new ResourceEntry { Size = size, Flags = flags, Key = key };

            if ((flags & EntryFlags.Complex) != 0)
            {
                // Map / bag entry
                entry.ParentRef = _r.ReadUInt32();
                uint count = _r.ReadUInt32();
                for (int i = 0; i < count; i++)
                {
                    var me = new MapEntry
                    {
                        Name = _r.ReadUInt32(),
                        Value = ParseResValue()
                    };
                    entry.MapEntries.Add(me);
                }
            }
            else
            {
                entry.Value = ParseResValue();
            }

            return entry;
        }

        private ResValue ParseResValue()
        {
            ushort size = _r.ReadUInt16();
            byte res0 = _r.ReadByte();
            var dataType = (ResValueType)_r.ReadByte();
            uint data = _r.ReadUInt32();
            return new ResValue { Size = size, Res0 = res0, DataType = dataType, Data = data };
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private (ChunkType type, ushort headerSize, uint chunkSize) ReadChunkHeader()
        {
            var type = (ChunkType)_r.ReadUInt16();
            ushort hdrSize = _r.ReadUInt16();
            uint size = _r.ReadUInt32();
            return (type, hdrSize, size);
        }

        private static void EnsureType(
            ResourcePackage pkg,
            byte typeId,
            Dictionary<byte, ResourceType> dict)
        {
            if (dict.ContainsKey(typeId)) return;

            string typeName = typeId > 0 && typeId <= pkg.TypeStringPool.Strings.Count
                ? pkg.TypeStringPool.Strings[typeId - 1]
                : $"type{typeId}";

            dict[typeId] = new ResourceType { Id = typeId, Name = typeName };
        }
    }
}
