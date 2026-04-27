using Slothful.Common;
using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Class
{
    /// <summary>An encoded value (used in annotations and static field initializers).</summary>
    public sealed class DexEncodedValue
    {
        public EncodedValueType ValueType { get; set; } = EncodedValueType.Null;
        public object? Value { get; set; }

        public static DexEncodedValue Null() => new() { ValueType = EncodedValueType.Null };
        public static DexEncodedValue FromInt(int v) => new() { ValueType = EncodedValueType.Int, Value = v };
        public static DexEncodedValue FromLong(long v) => new() { ValueType = EncodedValueType.Long, Value = v };
        public static DexEncodedValue FromFloat(float v) => new() { ValueType = EncodedValueType.Float, Value = v };
        public static DexEncodedValue FromDouble(double v) => new() { ValueType = EncodedValueType.Double, Value = v };
        public static DexEncodedValue FromString(string v) => new() { ValueType = EncodedValueType.String, Value = Guard.NotNull(v, nameof(v)) };
        public static DexEncodedValue FromBool(bool v) => new() { ValueType = EncodedValueType.Boolean, Value = v };
        public static DexEncodedValue FromType(DexType v) => new() { ValueType = EncodedValueType.Type, Value = Guard.NotNull(v, nameof(v)) };

        public override string ToString() => $"{ValueType}:{Value}";
    }
}
