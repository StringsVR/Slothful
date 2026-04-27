using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>
    /// A typed resource value as stored in a resource table entry.
    /// </summary>
    public sealed class ResValue
    {
        /// <summary>Size of this structure on disk (always 8).</summary>
        public ushort Size { get; set; } = 8;

        /// <summary>Reserved byte — always 0.</summary>
        public byte Res0 { get; set; }

        /// <summary>The data type.</summary>
        public ResValueType DataType { get; set; }

        /// <summary>The raw 32-bit data.</summary>
        public uint Data { get; set; }

        /// <summary>Returns the data interpreted as a signed integer.</summary>
        public int DataAsInt => (int)Data;

        /// <summary>Returns the data interpreted as a float.</summary>
        public float DataAsFloat => BitConverter.Int32BitsToSingle((int)Data);

        public override string ToString() => $"{DataType}: 0x{Data:X8}";

        internal ResValue Clone() => new() { Size = Size, Res0 = Res0, DataType = DataType, Data = Data };
    }
}
