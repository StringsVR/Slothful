using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Refs
{
    /// <summary>A method reference (class + name + proto).</summary>
    public sealed class DexMethodRef
    {
        public DexType Class { get; set; } = new("Ljava/lang/Object;");
        public DexProto Proto { get; set; } = new();
        public string Name { get; set; } = string.Empty;

        public override string ToString() => $"{Class.ClassName}.{Name}{Proto.ToSignature()}";
    }
}
