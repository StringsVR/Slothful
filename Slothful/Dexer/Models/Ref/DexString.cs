using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Refs
{
    /// <summary>A string entry in the DEX string pool.</summary>
    public sealed class DexString
    {
        public DexString(string value) => Value = value;

        public string Value { get; set; }

        public override string ToString() => Value;
    }
}
