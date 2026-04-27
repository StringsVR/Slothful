using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>
    /// A single key-value pair within a complex (bag) resource entry.
    /// </summary>
    public sealed class MapEntry
    {
        /// <summary>The attribute resource id that identifies this map key.</summary>
        public uint Name { get; set; }

        /// <summary>The value associated with this key.</summary>
        public ResValue Value { get; set; } = new();
    }
}
