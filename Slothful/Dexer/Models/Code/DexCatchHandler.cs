using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models.Code
{
    /// <summary>A single catch handler (type + handler address).</summary>
    public sealed class DexCatchHandler
    {
        public DexType ExceptionType { get; set; } = new("Ljava/lang/Throwable;");
        public uint HandlerAddr { get; set; }
    }

}
