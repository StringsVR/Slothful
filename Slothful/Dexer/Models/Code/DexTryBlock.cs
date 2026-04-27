using Slothful.Dexer.Models.Code;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Codes
{
    /// <summary>A try/catch handler block.</summary>
    public sealed class DexTryBlock
    {
        public uint StartAddr { get; set; }
        public ushort InsnCount { get; set; }
        public List<DexCatchHandler> Handlers { get; set; } = new();
        public uint? CatchAllAddr { get; set; }
    }
}
