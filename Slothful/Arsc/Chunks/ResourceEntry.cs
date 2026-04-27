using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>
    /// A single resource entry (simple or complex/map).
    /// </summary>
    public sealed class ResourceEntry
    {
        /// <summary>Size of the entry header on disk.</summary>
        public ushort Size { get; set; } = 8;

        /// <summary>Entry flags.</summary>
        public EntryFlags Flags { get; set; }

        /// <summary>Index into the type's key string pool.</summary>
        public uint Key { get; set; }

        /// <summary>For simple entries: the resource value.</summary>
        public ResValue? Value { get; set; }

        /// <summary>For complex (bag) entries: the parent resource id.</summary>
        public uint ParentRef { get; set; }

        /// <summary>For complex (bag) entries: the map entries.</summary>
        public List<MapEntry> MapEntries { get; set; } = new();

        /// <summary>Returns true when this is a complex (bag/map) entry.</summary>
        public bool IsComplex => (Flags & EntryFlags.Complex) != 0;
    }
}
