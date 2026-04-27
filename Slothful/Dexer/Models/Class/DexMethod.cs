using Slothful.Dexer.Models.Code;
using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Class
{
    /// <summary>A method definition within a DEX class.</summary>
    public sealed class DexMethod
    {
        /// <summary>Method name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Method prototype (return type + parameters).</summary>
        public DexProto Proto { get; set; } = new();

        /// <summary>Access flags.</summary>
        public AccessFlags AccessFlags { get; set; }

        /// <summary>Method body (null for abstract/native methods).</summary>
        public DexCode? Code { get; set; }

        /// <summary>Annotations on this method.</summary>
        public List<DexAnnotation> Annotations { get; set; } = new();

        /// <summary>Annotations on each parameter (index = parameter index).</summary>
        public List<List<DexAnnotation>> ParameterAnnotations { get; set; } = new();

        public bool IsStatic => AccessFlags.HasFlag(AccessFlags.Static);
        public bool IsAbstract => AccessFlags.HasFlag(AccessFlags.Abstract);
        public bool IsNative => AccessFlags.HasFlag(AccessFlags.Native);
        public bool IsPublic => AccessFlags.HasFlag(AccessFlags.Public);
        public bool IsPrivate => AccessFlags.HasFlag(AccessFlags.Private);
        public bool IsConstructor => AccessFlags.HasFlag(AccessFlags.Constructor);

        public override string ToString() => $"{AccessFlags} {Proto.ReturnType.Descriptor} {Name}{Proto.ToSignature()}";
    }
}
