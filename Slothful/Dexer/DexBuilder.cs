using Slothful.Dexer.Models.Class;
using Slothful.Dexer.Models.Code;
using Slothful.Dexer.Models.Codes;
using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer
{
    /// <summary>
    /// Fluent builder for constructing a <see cref="DexFile"/> from scratch.
    /// </summary>
    /// <example>
    /// <code>
    /// var dex = DexBuilder.Create("035")
    ///     .DefineClass("Lcom/example/Hello;", AccessFlags.Public)
    ///         .WithSuperClass("Ljava/lang/Object;")
    ///         .WithSourceFile("Hello.java")
    ///         .DefineMethod("greet", AccessFlags.Public)
    ///             .WithReturnType("V")
    ///             .WithBody(code => code
    ///                 .ReturnVoid())
    ///             .Add()
    ///         .BuildClass()
    ///     .Build();
    /// </code>
    /// </example>
    public sealed class DexBuilder
    {
        private readonly DexFile _dex;

        private DexBuilder(string version)
        {
            _dex = DexFile.Create(version);
        }

        public static DexBuilder Create(string version = "035") => new(version);

        public DexClassBuilder DefineClass(string descriptor,
            AccessFlags flags = AccessFlags.Public) =>
            new(this, descriptor, flags);

        internal void AddClass(DexClass cls) => _dex.Classes.Add(cls);

        public DexFile Build() => _dex;
    }

    /// <summary>Fluent builder for a single class definition.</summary>
    public sealed class DexClassBuilder
    {
        private readonly DexBuilder _parent;
        private readonly DexClass _class;

        internal DexClassBuilder(DexBuilder parent, string descriptor, AccessFlags flags)
        {
            _parent = parent;
            _class = new DexClass
            {
                Type = new DexType(descriptor),
                AccessFlags = flags,
                SuperClass = new DexType("Ljava/lang/Object;"),
            };
        }

        public DexClassBuilder WithSuperClass(string descriptor)
        {
            _class.SuperClass = new DexType(descriptor);
            return this;
        }

        public DexClassBuilder WithSourceFile(string fileName)
        {
            _class.SourceFile = fileName;
            return this;
        }

        public DexClassBuilder WithInterface(string descriptor)
        {
            _class.Interfaces.Add(new DexType(descriptor));
            return this;
        }

        public DexClassBuilder WithAnnotation(string typeDescriptor,
            Action<DexAnnotationBuilder>? configure = null)
        {
            var ann = new DexAnnotation { Type = new DexType(typeDescriptor) };
            configure?.Invoke(new DexAnnotationBuilder(ann));
            _class.Annotations.Add(ann);
            return this;
        }

        public DexFieldBuilder DefineField(string name, string typeDescriptor,
            AccessFlags flags = AccessFlags.Public) =>
            new(this, name, typeDescriptor, flags);

        public DexMethodBuilder DefineMethod(string name,
            AccessFlags flags = AccessFlags.Public) =>
            new(this, name, flags);

        internal void AddField(DexField field) => _class.AddField(field);
        internal void AddMethod(DexMethod method) => _class.AddMethod(method);

        /// <summary>Finalizes this class and returns to the parent file builder.</summary>
        public DexBuilder BuildClass()
        {
            _parent.AddClass(_class);
            return _parent;
        }

        /// <summary>Starts another class on the same file builder.</summary>
        public DexClassBuilder DefineClass(string descriptor,
            AccessFlags flags = AccessFlags.Public)
        {
            _parent.AddClass(_class);
            return new DexClassBuilder(_parent, descriptor, flags);
        }
    }

    /// <summary>Fluent builder for a field.</summary>
    public sealed class DexFieldBuilder
    {
        private readonly DexClassBuilder _parent;
        private readonly DexField _field;

        internal DexFieldBuilder(DexClassBuilder parent, string name, string typeDescriptor, AccessFlags flags)
        {
            _parent = parent;
            _field = new DexField
            {
                Name = name,
                Type = new DexType(typeDescriptor),
                AccessFlags = flags,
            };
        }

        public DexFieldBuilder WithInitialValue(DexEncodedValue value)
        {
            _field.InitialValue = value;
            return this;
        }

        public DexFieldBuilder WithAnnotation(string typeDescriptor,
            Action<DexAnnotationBuilder>? configure = null)
        {
            var ann = new DexAnnotation { Type = new DexType(typeDescriptor) };
            configure?.Invoke(new DexAnnotationBuilder(ann));
            _field.Annotations.Add(ann);
            return this;
        }

        /// <summary>Adds this field to the class and returns the class builder.</summary>
        public DexClassBuilder Add()
        {
            _parent.AddField(_field);
            return _parent;
        }
    }

    /// <summary>Fluent builder for a method.</summary>
    public sealed class DexMethodBuilder
    {
        private readonly DexClassBuilder _parent;
        private readonly DexMethod _method;

        internal DexMethodBuilder(DexClassBuilder parent, string name, AccessFlags flags)
        {
            _parent = parent;
            _method = new DexMethod
            {
                Name = name,
                AccessFlags = flags,
                Proto = new DexProto { ReturnType = new DexType("V") },
            };
        }

        public DexMethodBuilder WithReturnType(string descriptor)
        {
            _method.Proto.ReturnType = new DexType(descriptor);
            return this;
        }

        public DexMethodBuilder WithParameter(string typeDescriptor)
        {
            _method.Proto.Parameters.Add(new DexType(typeDescriptor));
            return this;
        }

        public DexMethodBuilder WithBody(Action<DexCodeBuilder> build)
        {
            var cb = new DexCodeBuilder();
            build(cb);
            _method.Code = cb.Build();
            return this;
        }

        public DexMethodBuilder WithAnnotation(string typeDescriptor,
            Action<DexAnnotationBuilder>? configure = null)
        {
            var ann = new DexAnnotation { Type = new DexType(typeDescriptor) };
            configure?.Invoke(new DexAnnotationBuilder(ann));
            _method.Annotations.Add(ann);
            return this;
        }

        /// <summary>Adds this method to the class and returns the class builder.</summary>
        public DexClassBuilder Add()
        {
            _parent.AddMethod(_method);
            return _parent;
        }
    }

    /// <summary>Fluent builder for annotation instances.</summary>
    public sealed class DexAnnotationBuilder
    {
        private readonly DexAnnotation _ann;

        internal DexAnnotationBuilder(DexAnnotation ann) => _ann = ann;

        public DexAnnotationBuilder WithElement(string name, DexEncodedValue value)
        {
            _ann.Elements.Add(new DexAnnotationElement { Name = name, Value = value });
            return this;
        }
        public DexAnnotationBuilder WithStringElement(string name, string value) =>
            WithElement(name, DexEncodedValue.FromString(value));
        public DexAnnotationBuilder WithIntElement(string name, int value) =>
            WithElement(name, DexEncodedValue.FromInt(value));
        public DexAnnotationBuilder WithBoolElement(string name, bool value) =>
            WithElement(name, DexEncodedValue.FromBool(value));
    }

    /// <summary>
    /// Fluent builder for Dalvik bytecode inside a method body.
    /// Maintains a register allocator and emits well-formed instruction words.
    /// </summary>
    public sealed class DexCodeBuilder
    {
        private readonly List<ushort> _insns = new();
        private ushort _registersSize = 4;
        private ushort _insSize = 0;
        private ushort _outsSize = 0;

        public DexCodeBuilder WithRegisters(ushort total, ushort ins = 0, ushort outs = 0)
        {
            _registersSize = total; _insSize = ins; _outsSize = outs;
            return this;
        }

        // ── Instruction emitters ─────────────────────────────────────────────────

        public DexCodeBuilder ReturnVoid()
        {
            Emit((ushort)Opcode.ReturnVoid);
            return this;
        }

        public DexCodeBuilder Return(byte reg)
        {
            Emit((ushort)((reg << 8) | (ushort)Opcode.Return));
            return this;
        }

        public DexCodeBuilder Const4(byte dest, int value)
        {
            Emit((ushort)(((value & 0xF) << 12) | ((dest & 0xF) << 8) | (ushort)Opcode.Const4));
            return this;
        }

        public DexCodeBuilder Const16(byte dest, short value)
        {
            Emit((ushort)((dest << 8) | (ushort)Opcode.Const16));
            Emit((ushort)value);
            return this;
        }

        public DexCodeBuilder Const(byte dest, int value)
        {
            Emit((ushort)((dest << 8) | (ushort)Opcode.Const));
            Emit((ushort)(value & 0xFFFF));
            Emit((ushort)((value >> 16) & 0xFFFF));
            return this;
        }

        public DexCodeBuilder Move(byte dest, byte src)
        {
            Emit((ushort)(((src & 0xF) << 12) | ((dest & 0xF) << 8) | (ushort)Opcode.Move));
            return this;
        }

        public DexCodeBuilder Goto(sbyte offset)
        {
            Emit((ushort)(((byte)offset << 8) | (ushort)Opcode.Goto));
            return this;
        }

        public DexCodeBuilder Nop()
        {
            Emit((ushort)Opcode.Nop);
            return this;
        }

        public DexCodeBuilder MonitorEnter(byte reg)
        {
            Emit((ushort)((reg << 8) | (ushort)Opcode.MonitorEnter));
            return this;
        }

        public DexCodeBuilder MonitorExit(byte reg)
        {
            Emit((ushort)((reg << 8) | (ushort)Opcode.MonitorExit));
            return this;
        }

        /// <summary>
        /// Emits a raw 16-bit instruction word (for advanced usage).
        /// </summary>
        public DexCodeBuilder EmitRaw(ushort word)
        {
            _insns.Add(word);
            return this;
        }

        private void Emit(ushort word) => _insns.Add(word);

        public DexCode Build() => new()
        {
            RegistersSize = _registersSize,
            InsSize = _insSize,
            OutsSize = _outsSize,
            Insns = _insns.ToArray(),
            Instructions = DecodeInstructions(_insns),
        };

        private static List<DexInstruction> DecodeInstructions(List<ushort> insns)
        {
            var result = new List<DexInstruction>();
            int i = 0;
            while (i < insns.Count)
            {
                var op = (Opcode)(insns[i] & 0xFF);
                result.Add(new DexInstruction
                {
                    Opcode = op,
                    Words = new[] { insns[i] },
                    Offset = (uint)i,
                });
                i++;
            }
            return result;
        }
    }
}
