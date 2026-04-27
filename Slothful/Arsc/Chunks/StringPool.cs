using Slothful.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>
    /// Represents an Android StringPool chunk.
    /// </summary>
    public sealed class StringPool
    {
        /// <summary>All strings stored in the pool.</summary>
        public List<string> Strings { get; } = new();

        /// <summary>Style spans (currently stored as raw data for round-trip).</summary>
        public List<byte[]> StyleData { get; } = new();

        /// <summary>Flags for this pool.</summary>
        public StringPoolFlags Flags { get; set; }

        /// <summary>Returns whether strings are UTF-8 encoded.</summary>
        public bool IsUtf8 => (Flags & StringPoolFlags.Utf8) != 0;

        /// <summary>Gets the string at the given index, or null.</summary>
        public string? Get(int index) => index >= 0 && index < Strings.Count ? Strings[index] : null;

        /// <summary>Gets the index of a string, or -1 if not found.</summary>
        public int IndexOf(string value)
        {
            value = Guard.NotNull(value, nameof(value));
            return Strings.IndexOf(value);
        }

        /// <summary>Adds a string to the pool if it is not already present and returns its index.</summary>
        public int Intern(string value)
        {
            value = Guard.NotNull(value, nameof(value));
            var idx = Strings.IndexOf(value);
            if (idx >= 0) return idx;
            Strings.Add(value);
            return Strings.Count - 1;
        }
    }
}
