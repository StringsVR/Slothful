using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text;

namespace Slothful.Dexer.Models.Codes
{
    /// <summary>A single Dalvik bytecode instruction.</summary>
    public sealed class DexInstruction
    {
        public Opcode Opcode { get; set; }

        /// <summary>Raw instruction words (including the opcode word).</summary>
        public ushort[] Words { get; set; } = Array.Empty<ushort>();

        /// <summary>Offset in code units from the start of the code item.</summary>
        public uint Offset { get; set; }

        public override string ToString() => $"[{Offset:X4}] {Opcode}";
    }
}
