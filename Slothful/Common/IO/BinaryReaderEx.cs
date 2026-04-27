using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Common.IO
{
    /// <summary>
    /// A thin wrapper around <see cref="BinaryReader"/> that adds:
    /// <list type="bullet">
    ///   <item>Absolute-offset seeking via <see cref="Seek(long)"/> / <see cref="Seek(uint)"/>.</item>
    ///   <item>ULEB128 and signed SLEB128 variable-length integer decoding.</item>
    ///   <item>MUTF-8 string decoding (the Modified UTF-8 encoding used in DEX files).</item>
    ///   <item>Optional byte-swap support for big-endian DEX files (rare in practice).</item>
    /// </list>
    /// The underlying stream <b>must</b> support seeking (e.g. <see cref="MemoryStream"/>
    /// or a regular file stream opened for reading).
    /// </summary>
    internal sealed class BinaryReaderEx: IDisposable
    {
        private readonly BinaryReader _reader;
        private readonly bool _reverseEndian;

        public BinaryReaderEx(Stream stream, bool reverseEndian = false)
        {
            stream = Guard.NotNull(stream, nameof(stream));
            Guard.Condition(stream.CanSeek, "The DEX reader requires a seekable stream.", nameof(stream));
            _reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            _reverseEndian = reverseEndian;
        }

        /// <summary>Current byte position in the underlying stream.</summary>
        public long Position
        {
            get => _reader.BaseStream.Position;
            set => _reader.BaseStream.Position = value;
        }

        /// <summary>Seeks to an absolute byte offset.</summary>
        public void Seek(long offset) => _reader.BaseStream.Seek(offset, SeekOrigin.Begin);

        /// <summary>Seeks to an absolute byte offset (uint overload for convenience).</summary>
        public void Seek(uint offset) => Seek((long)offset);

        /// <summary>Reads one unsigned byte.</summary>
        public byte ReadByte() => _reader.ReadByte();

        /// <summary>Reads <paramref name="count"/> raw bytes.</summary>
        public byte[] ReadBytes(int count) => _reader.ReadBytes(count);

        /// <summary>Reads <paramref name="count"/> chars (used for the 4-char version field).</summary>
        public char[] ReadChars(int count) => _reader.ReadChars(count);

        /// <summary>Reads a little-endian (or big-endian) unsigned 16-bit integer.</summary>
        public ushort ReadUInt16()
        {
            ushort v = _reader.ReadUInt16();
            return _reverseEndian ? BSwap16(v) : v;
        }

        /// <summary>Reads a little-endian (or big-endian) unsigned 32-bit integer.</summary>
        public uint ReadUInt32()
        {
            uint v = _reader.ReadUInt32();
            return _reverseEndian ? BSwap32(v) : v;
        }

        /// <summary>Reads a little-endian (or big-endian) signed 32-bit integer.</summary>
        public int ReadInt32() => (int)ReadUInt32();

        /// <summary>Decodes an unsigned LEB128-encoded integer.</summary>
        public uint ReadULeb128()
        {
            uint result = 0;
            int shift = 0;
            byte b;
            do
            {
                b = _reader.ReadByte();
                result |= (uint)(b & 0x7F) << shift;
                shift += 7;
            }
            while ((b & 0x80) != 0);

            return result;
        }

        /// <summary>Decodes a signed LEB128-encoded integer.</summary>
        public int ReadSLeb128()
        {
            int result = 0;
            int shift = 0;
            byte b;
            do
            {
                b = _reader.ReadByte();
                result |= (b & 0x7F) << shift;
                shift += 7;
            }
            while ((b & 0x80) != 0);

            if (shift < 32 && (b & 0x40) != 0)
                result |= -(1 << shift);

            return result;
        }

        /// <summary>Reads a DEX string_data_item.</summary>
        public string ReadMutf8()
        {
            ReadULeb128();

            var bytes = new List<byte>(64);
            byte b;
            while ((b = _reader.ReadByte()) != 0)
                bytes.Add(b);

            return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
        }

        private static ushort BSwap16(ushort v) => (ushort)((v << 8) | (v >> 8));

        private static uint BSwap32(uint v) =>
            ((v & 0x000000FFu) << 24) |
            ((v & 0x0000FF00u) << 8) |
            ((v & 0x00FF0000u) >> 8) |
            ((v & 0xFF000000u) >> 24);

        public void Dispose() => _reader.Dispose();
    }
}
