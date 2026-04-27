using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Class
{
    /// <summary>An annotation element (name + value pair).</summary>
    public sealed class DexAnnotationElement
    {
        public string Name { get; set; } = string.Empty;
        public DexEncodedValue Value { get; set; } = new DexEncodedValue();
    }
}
