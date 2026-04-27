using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Refs
{
    /// <summary>A method prototype (return type + parameter types).</summary>
    public sealed class DexProto
    {
        /// <summary>Shorty descriptor, e.g. "VIL".</summary>
        public string ShortyDescriptor { get; set; } = string.Empty;

        /// <summary>Return type.</summary>
        public DexType ReturnType { get; set; } = new("V");

        /// <summary>Parameter types (may be empty).</summary>
        public List<DexType> Parameters { get; set; } = new();

        /// <summary>Builds a readable signature like "(int, String) → void".</summary>
        public string ToSignature()
        {
            var parms = string.Join(", ", Parameters.Select(p => p.ClassName));
            return $"({parms}) → {ReturnType.ClassName}";
        }

        public override string ToString() => ToSignature();
    }
}
