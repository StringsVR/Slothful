using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Class
{
    /// <summary>An encoded annotation (type + elements).</summary>
    public sealed class DexAnnotation
    {
        public DexType Type { get; set; } = new("Ljava/lang/annotation/Annotation;");
        public List<DexAnnotationElement> Elements { get; set; } = new();
    }
}
