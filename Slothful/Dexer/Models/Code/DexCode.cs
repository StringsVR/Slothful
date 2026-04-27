using Slothful.Dexer.Models.Codes;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Code
{
    /// <summary>Represents the code body of a DEX method.</summary>
    public sealed class DexCode
    {
        /// <summary>Total number of registers used.</summary>
        public ushort RegistersSize { get; set; }

        /// <summary>Number of registers used for incoming arguments.</summary>
        public ushort InsSize { get; set; }

        /// <summary>Number of registers for outgoing arguments.</summary>
        public ushort OutsSize { get; set; }

        /// <summary>Debug info offset (0 if none).</summary>
        public uint DebugInfoOff { get; set; }

        /// <summary>Raw bytecode words.</summary>
        public ushort[] Insns { get; set; } = Array.Empty<ushort>();

        /// <summary>Decoded instructions (populated by the reader).</summary>
        public List<DexInstruction> Instructions { get; set; } = new();

        /// <summary>Try/catch blocks.</summary>
        public List<DexTryBlock> TryBlocks { get; set; } = new();

        /// <summary>Raw debug info bytes (preserved verbatim unless modified).</summary>
        public byte[] DebugInfo { get; set; } = Array.Empty<byte>();
    }
}
