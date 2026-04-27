using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Class
{
    /// <summary>A field definition within a DEX class.</summary>
    public sealed class DexField
    {
        /// <summary>Field name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Field type descriptor.</summary>
        public DexType Type { get; set; } = new("Ljava/lang/Object;");

        /// <summary>Access flags (public, private, static, final, etc.).</summary>
        public AccessFlags AccessFlags { get; set; }

        /// <summary>Static field initial value (null if none or instance field).</summary>
        public DexEncodedValue? InitialValue { get; set; }

        /// <summary>Annotations on this field.</summary>
        public List<DexAnnotation> Annotations { get; set; } = new();

        public bool IsStatic => AccessFlags.HasFlag(AccessFlags.Static);
        public bool IsPublic => AccessFlags.HasFlag(AccessFlags.Public);
        public bool IsPrivate => AccessFlags.HasFlag(AccessFlags.Private);
        public bool IsFinal => AccessFlags.HasFlag(AccessFlags.Final);

        public override string ToString() => $"{AccessFlags} {Type.Descriptor} {Name}";
    }
}
