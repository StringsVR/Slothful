using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Refs
{
    /// <summary>A field reference (class + name + type).</summary>
    public sealed class DexFieldRef
    {
        public DexType Class { get; set; } = new("Ljava/lang/Object;");
        public DexType Type { get; set; } = new("Ljava/lang/Object;");
        public string Name { get; set; } = string.Empty;

        public override string ToString() => $"{Class.ClassName}.{Name} : {Type.Descriptor}";
    }
}
