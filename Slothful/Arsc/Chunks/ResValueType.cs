using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>
    /// Data type of a <see cref="ResValue"/>.
    /// </summary>
    public enum ResValueType : byte
    {
        /// <summary>No value.</summary>
        Null = 0x00,
        /// <summary>Reference to another resource.</summary>
        Reference = 0x01,
        /// <summary>Attribute reference.</summary>
        Attribute = 0x02,
        /// <summary>Index into the package's string pool.</summary>
        String = 0x03,
        /// <summary>Single-precision float.</summary>
        Float = 0x04,
        /// <summary>Dimension value (encoded).</summary>
        Dimension = 0x05,
        /// <summary>Fraction value (encoded).</summary>
        Fraction = 0x06,
        /// <summary>Dynamic reference to another resource.</summary>
        DynReference = 0x07,
        /// <summary>Dynamic attribute reference.</summary>
        DynAttribute = 0x08,
        /// <summary>Decimal integer.</summary>
        IntDec = 0x10,
        /// <summary>Hexadecimal integer.</summary>
        IntHex = 0x11,
        /// <summary>Boolean integer (0 = false, non-zero = true).</summary>
        IntBoolean = 0x12,
        /// <summary>ARGB8 color.</summary>
        IntColorArgb8 = 0x1c,
        /// <summary>RGB8 color.</summary>
        IntColorRgb8 = 0x1d,
        /// <summary>ARGB4 color.</summary>
        IntColorArgb4 = 0x1e,
        /// <summary>RGB4 color.</summary>
        IntColorRgb4 = 0x1f,
    }
}
