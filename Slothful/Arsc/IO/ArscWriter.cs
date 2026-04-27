using Slothful.Arsc.Chunks;
using Slothful.Arsc.Models;
using Slothful.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.IO
{
    // <summary>
    /// Writes an Android .arsc resource table to a stream or byte array.
    /// </summary>
    public sealed class ArscWriter
    {
        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>Serializes a <see cref="ResourceTable"/> to a byte array.</summary>
        public static byte[] Write(ResourceTable table)
        {
            using var ms = new MemoryStream();
            Write(table, ms);
            return ms.ToArray();
        }

        /// <summary>Serializes a <see cref="ResourceTable"/> to the given stream.</summary>
        public static void Write(ResourceTable table, Stream stream)
        {
            table = Guard.NotNull(table, nameof(table));
            stream = Guard.NotNull(stream, nameof(stream));
            Guard.Condition(stream.CanSeek, "The .arsc writer requires a seekable stream.", nameof(stream));
            using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            var writer = new ArscWriter(w);
            writer.WriteTable(table);
        }

        // ------------------------------------------------------------------ //
        //  Private state
        // ------------------------------------------------------------------ //

        private readonly BinaryWriter _w;

        private ArscWriter(BinaryWriter w) => _w = w;

        // ------------------------------------------------------------------ //
        //  Top-level table
        // ------------------------------------------------------------------ //

        private void WriteTable(ResourceTable table)
        {
            table = Guard.NotNull(table, nameof(table));
            long tableStart = _w.BaseStream.Position;

            // Chunk header placeholder
            WriteChunkHeaderPlaceholder(out long headerSizePos, out long chunkSizePos);

            // Package count
            _w.Write((uint)table.Packages.Count);

            // Finalize header: type=0x0002, headerSize=12
            PatchChunkHeader(tableStart, headerSizePos, chunkSizePos, ChunkType.Table, 12);

            // Global string pool
            WriteStringPool(table.GlobalStringPool);

            // Packages
            foreach (var pkg in table.Packages)
                WritePackage(pkg);

            // Patch chunk size
            PatchSize(tableStart, chunkSizePos);
        }

        // ------------------------------------------------------------------ //
        //  StringPool
        // ------------------------------------------------------------------ //

        private void WriteStringPool(StringPool pool)
        {
            long chunkStart = _w.BaseStream.Position;
            WriteChunkHeaderPlaceholder(out long headerSizePos, out long chunkSizePos);

            bool isUtf8 = pool.IsUtf8;

            _w.Write((uint)pool.Strings.Count);
            _w.Write((uint)0); // styleCount (styles not fully supported)
            _w.Write((uint)pool.Flags);

            // stringsStart placeholder
            long stringsStartPos = _w.BaseStream.Position;
            _w.Write((uint)0);
            // stylesStart (0 = no styles)
            _w.Write((uint)0);

            // Encode strings
            var encodedStrings = new List<byte[]>(pool.Strings.Count);
            foreach (var s in pool.Strings)
                encodedStrings.Add(isUtf8 ? EncodeUtf8String(s) : EncodeUtf16String(s));

            // Write offsets
            uint offset = 0;
            foreach (var es in encodedStrings)
            {
                _w.Write(offset);
                offset += (uint)es.Length;
            }

            // Align to 4 bytes for the strings block
            long headerEnd = _w.BaseStream.Position;
            // The header size is from chunkStart to here (including offsets)
            uint headerSize = (uint)(_w.BaseStream.Position - chunkStart);

            // Patch stringsStart
            long afterOffsets = _w.BaseStream.Position;
            _w.BaseStream.Seek(stringsStartPos, SeekOrigin.Begin);
            _w.Write(headerSize);
            _w.BaseStream.Seek(afterOffsets, SeekOrigin.Begin);

            // Write string data
            foreach (var es in encodedStrings)
                _w.Write(es);

            // Align to 4 bytes
            long dataEnd = _w.BaseStream.Position;
            long diff = dataEnd - chunkStart;
            long pad = (4 - (diff % 4)) % 4;
            for (long i = 0; i < pad; i++) _w.Write((byte)0);

            PatchChunkHeader(chunkStart, headerSizePos, chunkSizePos, ChunkType.StringPool, (ushort)headerSize);
            PatchSize(chunkStart, chunkSizePos);
        }

        private static byte[] EncodeUtf8String(string s)
        {
            var ms = new MemoryStream();
            var bytes = System.Text.Encoding.UTF8.GetBytes(s);
            WriteUtf8Len(ms, s.Length);
            WriteUtf8Len(ms, bytes.Length);
            ms.Write(bytes, 0, bytes.Length);
            ms.WriteByte(0); // null terminator
            return ms.ToArray();
        }

        private static void WriteUtf8Len(MemoryStream ms, int len)
        {
            if (len > 0x7F)
            {
                ms.WriteByte((byte)(0x80 | (len >> 8)));
                ms.WriteByte((byte)(len & 0xFF));
            }
            else
            {
                ms.WriteByte((byte)len);
            }
        }

        private static byte[] EncodeUtf16String(string s)
        {
            var ms = new MemoryStream();
            int len = s.Length;
            if (len > 0x7FFF)
            {
                ms.Write(BitConverter.GetBytes((ushort)(0x8000 | (len >> 16))), 0, 2);
                ms.Write(BitConverter.GetBytes((ushort)(len & 0xFFFF)), 0, 2);
            }
            else
            {
                ms.Write(BitConverter.GetBytes((ushort)len), 0, 2);
            }
            var bytes = System.Text.Encoding.Unicode.GetBytes(s);
            ms.Write(bytes, 0, bytes.Length);
            ms.Write(new byte[2], 0, 2); // null terminator (UTF-16)
            return ms.ToArray();
        }

        // ------------------------------------------------------------------ //
        //  Package
        // ------------------------------------------------------------------ //

        private void WritePackage(ResourcePackage pkg)
        {
            pkg = Guard.NotNull(pkg, nameof(pkg));
            long chunkStart = _w.BaseStream.Position;
            WriteChunkHeaderPlaceholder(out long headerSizePos, out long chunkSizePos);

            _w.Write(pkg.Id);

            // Package name: 256 bytes (128 UTF-16 chars)
            var nameBytes = System.Text.Encoding.Unicode.GetBytes(Guard.NotNullOrWhiteSpace(pkg.Name, nameof(pkg.Name)));
            byte[] namePad = new byte[256];
            Buffer.BlockCopy(nameBytes, 0, namePad, 0, Math.Min(nameBytes.Length, 254));
            _w.Write(namePad);

            // Offsets will be patched
            long typeStringsOffsetPos = _w.BaseStream.Position;
            _w.Write((uint)0); // typeStringsOffset
            _w.Write((uint)(pkg.TypeStringPool.Strings.Count > 0 ? pkg.TypeStringPool.Strings.Count - 1 : 0)); // lastPublicType
            long keyStringsOffsetPos = _w.BaseStream.Position;
            _w.Write((uint)0); // keyStringsOffset
            _w.Write((uint)(pkg.KeyStringPool.Strings.Count > 0 ? pkg.KeyStringPool.Strings.Count - 1 : 0));   // lastPublicKey
            _w.Write((uint)0); // typeIdOffset

            uint headerSize = (uint)(_w.BaseStream.Position - chunkStart);

            // Patch typeStringsOffset
            long typePoolStart = _w.BaseStream.Position;
            long typePoolOffset = typePoolStart - chunkStart;
            WriteStringPool(pkg.TypeStringPool);
            long keyPoolStart = _w.BaseStream.Position;
            long keyPoolOffset = keyPoolStart - chunkStart;
            WriteStringPool(pkg.KeyStringPool);

            long afterPools = _w.BaseStream.Position;
            _w.BaseStream.Seek(typeStringsOffsetPos, SeekOrigin.Begin);
            _w.Write((uint)typePoolOffset);
            _w.BaseStream.Seek(keyStringsOffsetPos, SeekOrigin.Begin);
            _w.Write((uint)keyPoolOffset);
            _w.BaseStream.Seek(afterPools, SeekOrigin.Begin);

            // Write TypeSpec and Type chunks for each type
            foreach (var type in pkg.Types.OrderBy(t => t.Id))
            {
                WriteTypeSpec(type);
                foreach (var cfg in type.Configs)
                    WriteTypeConfig(type, cfg);
            }

            PatchChunkHeader(chunkStart, headerSizePos, chunkSizePos, ChunkType.TablePackage, (ushort)headerSize);
            PatchSize(chunkStart, chunkSizePos);
        }

        // ------------------------------------------------------------------ //
        //  TypeSpec
        // ------------------------------------------------------------------ //

        private void WriteTypeSpec(ResourceType type)
        {
            type = Guard.NotNull(type, nameof(type));
            long chunkStart = _w.BaseStream.Position;
            WriteChunkHeaderPlaceholder(out long headerSizePos, out long chunkSizePos);

            _w.Write((byte)type.Id);
            _w.Write((byte)0);  // res0
            _w.Write((ushort)0); // res1

            uint entryCount = (uint)type.SpecFlags.Count;
            _w.Write(entryCount);

            uint headerSize = (uint)(_w.BaseStream.Position - chunkStart);

            foreach (var flag in type.SpecFlags)
                _w.Write(flag);

            PatchChunkHeader(chunkStart, headerSizePos, chunkSizePos, ChunkType.TableTypeSpec, (ushort)headerSize);
            PatchSize(chunkStart, chunkSizePos);
        }

        // ------------------------------------------------------------------ //
        //  TypeConfig (ResTable_type)
        // ------------------------------------------------------------------ //

        private void WriteTypeConfig(ResourceType type, ResourceTypeConfig cfg)
        {
            type = Guard.NotNull(type, nameof(type));
            cfg = Guard.NotNull(cfg, nameof(cfg));
            long chunkStart = _w.BaseStream.Position;
            WriteChunkHeaderPlaceholder(out long headerSizePos, out long chunkSizePos);

            _w.Write((byte)type.Id);
            _w.Write((byte)0); // flags
            _w.Write((ushort)0); // reserved
            _w.Write((uint)cfg.Entries.Count);

            // entriesStart placeholder
            long entriesStartPos = _w.BaseStream.Position;
            _w.Write((uint)0);

            // Config block
            WriteResConfig(cfg.Config);

            // Entry offsets
            uint headerSize = (uint)(_w.BaseStream.Position - chunkStart);

            // Serialize entries first to a MemoryStream to compute offsets
            var entryBuffers = new List<byte[]?>(cfg.Entries.Count);
            foreach (var entry in cfg.Entries)
            {
                if (entry is null)
                    entryBuffers.Add(null);
                else
                    entryBuffers.Add(SerializeEntry(entry));
            }

            // Write offsets
            uint runningOffset = 0;
            foreach (var buf in entryBuffers)
            {
                if (buf is null)
                    _w.Write(0xFFFFFFFFu);
                else
                {
                    _w.Write(runningOffset);
                    runningOffset += (uint)buf.Length;
                }
            }

            long afterOffsets = _w.BaseStream.Position;

            // entriesStart = distance from chunkStart to where entry data begins
            uint entriesStart = (uint)(afterOffsets - chunkStart);
            _w.BaseStream.Seek(entriesStartPos, SeekOrigin.Begin);
            _w.Write(entriesStart);
            _w.BaseStream.Seek(afterOffsets, SeekOrigin.Begin);

            // Write entry data
            foreach (var buf in entryBuffers)
            {
                if (buf is not null)
                    _w.Write((byte[])buf);
            }

            PatchChunkHeader(chunkStart, headerSizePos, chunkSizePos, ChunkType.TableType, (ushort)headerSize);
            PatchSize(chunkStart, chunkSizePos);
        }

        // ------------------------------------------------------------------ //
        //  ResConfig
        // ------------------------------------------------------------------ //

        private void WriteResConfig(ResConfig c)
        {
            c = Guard.NotNull(c, nameof(c));
            if (c.RawBytes is not null)
            {
                // Round-trip: write original bytes (they already include the size field)
                _w.Write(c.Size);
                _w.Write(c.RawBytes);
                return;
            }

            // Minimal config (32 bytes)
            _w.Write((uint)32); // size
            _w.Write((ushort)0); // mcc
            _w.Write((ushort)0); // mnc

            byte[] lang = new byte[2];
            byte[] reg = new byte[2];
            if (c.Language.Length >= 1) lang[0] = (byte)c.Language[0];
            if (c.Language.Length >= 2) lang[1] = (byte)c.Language[1];
            if (c.Region.Length >= 1) reg[0] = (byte)c.Region[0];
            if (c.Region.Length >= 2) reg[1] = (byte)c.Region[1];
            _w.Write(lang);
            _w.Write(reg);

            _w.Write((byte)c.Orientation);
            _w.Write((byte)c.Touchscreen);
            _w.Write(c.Density);
            _w.Write(c.Keyboard);
            _w.Write(c.Navigation);
            _w.Write(c.InputFlags);
            _w.Write((byte)0); // inputPad0

            _w.Write((ushort)0); // screenWidth
            _w.Write((ushort)0); // screenHeight
            _w.Write(c.SdkVersion);
            _w.Write(c.MinorVersion);
        }

        // ------------------------------------------------------------------ //
        //  Entry serialization
        // ------------------------------------------------------------------ //

        private static byte[] SerializeEntry(ResourceEntry entry)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);

            w.Write(entry.Size);
            w.Write((ushort)entry.Flags);
            w.Write(entry.Key);

            if (entry.IsComplex)
            {
                w.Write(entry.ParentRef);
                w.Write((uint)entry.MapEntries.Count);
                foreach (var me in entry.MapEntries)
                {
                    w.Write(me.Name);
                    WriteResValue(w, me.Value);
                }
            }
            else if (entry.Value is not null)
            {
                WriteResValue(w, entry.Value);
            }

            return ms.ToArray();
        }

        private static void WriteResValue(BinaryWriter w, ResValue v)
        {
            w.Write(v.Size);
            w.Write(v.Res0);
            w.Write((byte)v.DataType);
            w.Write(v.Data);
        }

        // ------------------------------------------------------------------ //
        //  Chunk header helpers
        // ------------------------------------------------------------------ //

        private void WriteChunkHeaderPlaceholder(out long headerSizePos, out long chunkSizePos)
        {
            _w.Write((ushort)0); // type placeholder
            headerSizePos = _w.BaseStream.Position;
            _w.Write((ushort)0); // headerSize placeholder
            chunkSizePos = _w.BaseStream.Position;
            _w.Write((uint)0);   // chunkSize placeholder
        }

        private void PatchChunkHeader(
            long chunkStart,
            long headerSizePos,
            long chunkSizePos,
            ChunkType type,
            ushort headerSize)
        {
            long current = _w.BaseStream.Position;

            // Patch type (2 bytes before headerSizePos)
            _w.BaseStream.Seek(chunkStart, SeekOrigin.Begin);
            _w.Write((ushort)type);

            _w.BaseStream.Seek(headerSizePos, SeekOrigin.Begin);
            _w.Write(headerSize);

            _w.BaseStream.Seek(current, SeekOrigin.Begin);
        }

        private void PatchSize(long chunkStart, long chunkSizePos)
        {
            long current = _w.BaseStream.Position;
            uint size = (uint)(current - chunkStart);
            _w.BaseStream.Seek(chunkSizePos, SeekOrigin.Begin);
            _w.Write(size);
            _w.BaseStream.Seek(current, SeekOrigin.Begin);
        }
    }
}
