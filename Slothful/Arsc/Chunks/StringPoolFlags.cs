using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>
    /// Flags that can be set on a StringPool chunk.
    /// </summary>
    [Flags]
    public enum StringPoolFlags : uint
    {
        /// <summary>No flags.</summary>
        None = 0x00000000,
        /// <summary>Strings are sorted.</summary>
        Sorted = 0x00000001,
        /// <summary>Strings are encoded in UTF-8 (otherwise UTF-16).</summary>
        Utf8 = 0x00000100,
    }
}
