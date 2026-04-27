using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Class
{
    /// <summary>A full class definition in a DEX file.</summary>
    public sealed class DexClass
    {
        /// <summary>The class type descriptor (e.g. "Lcom/example/Foo;").</summary>
        public DexType Type { get; set; } = new("Ljava/lang/Object;");

        /// <summary>Class access flags.</summary>
        public AccessFlags AccessFlags { get; set; }

        /// <summary>Superclass type (null only for java.lang.Object).</summary>
        public DexType? SuperClass { get; set; }

        /// <summary>Interfaces this class implements.</summary>
        public List<DexType> Interfaces { get; set; } = new();

        /// <summary>Path to the source file (may be null).</summary>
        public string? SourceFile { get; set; }

        /// <summary>Instance fields (non-static).</summary>
        public List<DexField> InstanceFields { get; set; } = new();

        /// <summary>Static fields.</summary>
        public List<DexField> StaticFields { get; set; } = new();

        /// <summary>Direct methods (static, private, or constructors).</summary>
        public List<DexMethod> DirectMethods { get; set; } = new();

        /// <summary>Virtual methods (overrideable instance methods).</summary>
        public List<DexMethod> VirtualMethods { get; set; } = new();

        /// <summary>Class-level annotations.</summary>
        public List<DexAnnotation> Annotations { get; set; } = new();

        // --- Convenience helpers ---

        public string ClassName => Type.ClassName;

        public IEnumerable<DexField> AllFields => StaticFields.Concat(InstanceFields);
        public IEnumerable<DexMethod> AllMethods => DirectMethods.Concat(VirtualMethods);

        public DexMethod? FindMethod(string name) => AllMethods.FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.Ordinal));

        public DexField? FindField(string name) => AllFields.FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.Ordinal));

        public void AddMethod(DexMethod method)
        {
            if (method.IsStatic || method.IsPrivate || method.IsConstructor)
                DirectMethods.Add(method);
            else
                VirtualMethods.Add(method);
        }

        public void AddField(DexField field)
        {
            if (field.IsStatic) StaticFields.Add(field);
            else InstanceFields.Add(field);
        }

        public override string ToString() => $"{AccessFlags} class {ClassName}";
    }
}
