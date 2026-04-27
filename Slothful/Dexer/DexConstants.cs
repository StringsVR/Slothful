using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer
{
    /// <summary>DEX file format constants.</summary>
    public static class DexConstants
    {
        public static readonly byte[] Magic = { 0x64, 0x65, 0x78, 0x0A }; // "dex\n"
        public const string Version035 = "035\0";
        public const string Version037 = "037\0";
        public const string Version038 = "038\0";
        public const string Version039 = "039\0";
        public const int HeaderSize = 0x70;
        public const uint Endian = 0x12345678;
        public const uint ReverseEndian = 0x78563412;
        public const uint NoIndex = 0xFFFFFFFF;
    }

    /// <summary>Access flags used on classes, methods, and fields.</summary>
    [Flags]
    public enum AccessFlags : uint
    {
        None = 0x0000,
        Public = 0x0001,
        Private = 0x0002,
        Protected = 0x0004,
        Static = 0x0008,
        Final = 0x0010,
        Synchronized = 0x0020,
        Volatile = 0x0040,
        Bridge = 0x0040,
        Transient = 0x0080,
        Varargs = 0x0080,
        Native = 0x0100,
        Interface = 0x0200,
        Abstract = 0x0400,
        Strict = 0x0800,
        Synthetic = 0x1000,
        Annotation = 0x2000,
        Enum = 0x4000,
        Constructor = 0x10000,
        DeclaredSynchronized = 0x20000,
    }

    /// <summary>Dalvik bytecode opcodes.</summary>
    public enum Opcode : byte
    {
        Nop = 0x00,
        Move = 0x01,
        MoveFrom16 = 0x02,
        Move16 = 0x03,
        MoveWide = 0x04,
        MoveWideFrom16 = 0x05,
        MoveWide16 = 0x06,
        MoveObject = 0x07,
        MoveObjectFrom16 = 0x08,
        MoveObject16 = 0x09,
        MoveResult = 0x0A,
        MoveResultWide = 0x0B,
        MoveResultObject = 0x0C,
        MoveException = 0x0D,
        ReturnVoid = 0x0E,
        Return = 0x0F,
        ReturnWide = 0x10,
        ReturnObject = 0x11,
        Const4 = 0x12,
        Const16 = 0x13,
        Const = 0x14,
        ConstHigh16 = 0x15,
        ConstWide16 = 0x16,
        ConstWide32 = 0x17,
        ConstWide = 0x18,
        ConstWideHigh16 = 0x19,
        ConstString = 0x1A,
        ConstStringJumbo = 0x1B,
        ConstClass = 0x1C,
        MonitorEnter = 0x1D,
        MonitorExit = 0x1E,
        CheckCast = 0x1F,
        InstanceOf = 0x20,
        ArrayLength = 0x21,
        NewInstance = 0x22,
        NewArray = 0x23,
        InvokeVirtual = 0x6E,
        InvokeSuper = 0x6F,
        InvokeDirect = 0x70,
        InvokeStatic = 0x71,
        InvokeInterface = 0x72,
        Goto = 0x28,
        Goto16 = 0x29,
        Goto32 = 0x2A,
        IfEq = 0x32,
        IfNe = 0x33,
        IfLt = 0x34,
        IfGe = 0x35,
        IfGt = 0x36,
        IfLe = 0x37,
        IfEqz = 0x38,
        IfNez = 0x39,
        IfLtz = 0x3A,
        IfGez = 0x3B,
        IfGtz = 0x3C,
        IfLez = 0x3D,
        Iget = 0x52,
        IgetWide = 0x53,
        IgetObject = 0x54,
        IgetBoolean = 0x55,
        IgetByte = 0x56,
        IgetChar = 0x57,
        IgetShort = 0x58,
        Iput = 0x59,
        IputWide = 0x5A,
        IputObject = 0x5B,
        IputBoolean = 0x5C,
        IputByte = 0x5D,
        IputChar = 0x5E,
        IputShort = 0x5F,
        Sget = 0x60,
        SgetWide = 0x61,
        SgetObject = 0x62,
        SgetBoolean = 0x63,
        SgetByte = 0x64,
        SgetChar = 0x65,
        SgetShort = 0x66,
        Sput = 0x67,
        SputWide = 0x68,
        SputObject = 0x69,
        SputBoolean = 0x6A,
        SputByte = 0x6B,
        SputChar = 0x6C,
        SputShort = 0x6D,
        AddInt = 0x90,
        SubInt = 0x91,
        MulInt = 0x92,
        DivInt = 0x93,
        RemInt = 0x94,
        AndInt = 0x95,
        OrInt = 0x96,
        XorInt = 0x97,
    }

    /// <summary>Value types for encoded_value in annotations/arrays.</summary>
    public enum EncodedValueType : byte
    {
        Byte = 0x00,
        Short = 0x02,
        Char = 0x03,
        Int = 0x04,
        Long = 0x06,
        Float = 0x10,
        Double = 0x11,
        MethodType = 0x15,
        MethodHandle = 0x16,
        String = 0x17,
        Type = 0x18,
        Field = 0x19,
        Method = 0x1A,
        Enum = 0x1B,
        Array = 0x1C,
        Annotation = 0x1D,
        Null = 0x1E,
        Boolean = 0x1F,
    }
}
