using Slothful.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Refs
{
    /// <summary>A type descriptor (e.g. "Ljava/lang/String;", "I", "[B").</summary>
    public sealed class DexType
    {
        public DexType(string descriptor) => Descriptor = ValidateDescriptor(descriptor);

        /// <summary>The full JVM type descriptor.</summary>
        public string Descriptor { get; set; }

        /// <summary>Human-readable class name (strips L…; framing).</summary>
        public string ClassName => Descriptor.StartsWith('L') && Descriptor.EndsWith(';')
            ? Descriptor[1..^1].Replace('/', '.')
            : Descriptor;

        public bool IsArray => Descriptor.StartsWith('[');
        public bool IsPrimitive => Descriptor.Length == 1 && "VZBSCIJFD".Contains(Descriptor[0]);
        public bool IsObject => Descriptor.StartsWith('L');

        public override string ToString() => Descriptor;
        public override bool Equals(object? obj) => obj is DexType t && string.Equals(t.Descriptor, Descriptor, StringComparison.Ordinal);
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Descriptor);

        private static string ValidateDescriptor(string? descriptor)
        {
            descriptor = Guard.NotNullOrWhiteSpace(descriptor, nameof(descriptor));
            return descriptor;
        }
    }
}
