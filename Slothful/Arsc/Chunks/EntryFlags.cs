using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>Flags that can be set on a resource entry.</summary>
    [Flags]
    public enum EntryFlags : ushort
    {
        /// <summary>No flags.</summary>
        None = 0x0000,
        /// <summary>This entry is complex (bag/map).</summary>
        Complex = 0x0001,
        /// <summary>This entry is public.</summary>
        Public = 0x0002,
        /// <summary>This entry is weak.</summary>
        Weak = 0x0004,
    }
}
