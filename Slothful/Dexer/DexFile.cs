using Slothful.Common;
using Slothful.Dexer.Models;
using Slothful.Dexer.Models.Class;
using Slothful.Dexer.Models.Refs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer
{
    /// <summary>
    /// The top-level object representing a parsed or newly constructed DEX file.
    /// Provides a API for reading, searching, and modifying classes, methods, and fields.
    /// </summary>
    public sealed class DexFile
    {
        #region Interal Pools

        internal DexHeader Header { get; set; } = new();
        internal List<DexString> StringPool { get; set; } = new();
        internal List<DexType> TypePool { get; set; } = new();
        internal List<DexProto> ProtoPool { get; set; } = new();
        internal List<DexFieldRef> FieldRefPool { get; set; } = new();
        internal List<DexMethodRef> MethodRefPool { get; set; } = new();

        #endregion

        #region Public Surface

        /// <summary>All class definitions in this DEX file.</summary>
        public List<DexClass> Classes { get; set; } = new();

        /// <summary>DEX version string (e.g. "035").</summary>
        public string Version
        {
            get => Header.Version.TrimEnd('\0');
            set => Header.Version = NormalizeVersion(value);
        }

        #endregion

        #region Lookup Helpers

        /// <summary>Finds a class by its full descriptor or dotted class name.</summary>
        public DexClass? FindClass(string name)
        {
            name = Guard.NotNullOrWhiteSpace(name, nameof(name));
            var descriptor = name.StartsWith("L", StringComparison.Ordinal) ? name : $"L{name.Replace('.', '/')};";
            return Classes.FirstOrDefault(c => string.Equals(c.Type.Descriptor, descriptor, StringComparison.Ordinal));
        }

        /// <summary>Finds all methods across all classes with the given name.</summary>
        public IEnumerable<(DexClass Class, DexMethod Method)> FindMethods(string methodName)
        {
            methodName = Guard.NotNullOrWhiteSpace(methodName, nameof(methodName));
            return Classes.SelectMany(c => c.AllMethods
                .Where(m => string.Equals(m.Name, methodName, StringComparison.Ordinal))
                .Select(m => (c, m)));
        }

        /// <summary>Finds all fields across all classes with the given name.</summary>
        public IEnumerable<(DexClass Class, DexField Field)> FindFields(string fieldName)
        {
            fieldName = Guard.NotNullOrWhiteSpace(fieldName, nameof(fieldName));
            return Classes.SelectMany(c => c.AllFields
                .Where(f => string.Equals(f.Name, fieldName, StringComparison.Ordinal))
                .Select(f => (c, f)));
        }

        /// <summary>Returns all unique string literals referenced across all code.</summary>
        public IEnumerable<string> AllStringLiterals() => StringPool.Select(s => s.Value).Distinct(StringComparer.Ordinal);

        #endregion

        #region Mutable Helpers

        /// <summary>Adds a new class to the DEX file.</summary>
        public DexClass AddClass(string descriptor, AccessFlags flags = AccessFlags.Public,
            string? superClass = "Ljava/lang/Object;")
        {
            descriptor = ValidateClassDescriptor(descriptor);
            if (superClass is not null)
                superClass = ValidateTypeDescriptor(superClass);

            var cls = new DexClass
            {
                Type = new DexType(descriptor),
                AccessFlags = flags,
                SuperClass = superClass is null ? null : new DexType(superClass),
            };
            Classes.Add(cls);
            return cls;
        }

        /// <summary>Removes a class by descriptor. Returns true if removed.</summary>
        public bool RemoveClass(string descriptor)
        {
            var cls = FindClass(descriptor);
            if (cls is null) return false;
            Classes.Remove(cls);
            return true;
        }

        /// <summary>Renames a class (updates descriptor and all cross-references).</summary>
        public void RenameClass(string oldDescriptor, string newDescriptor)
        {
            oldDescriptor = ValidateClassDescriptor(oldDescriptor);
            newDescriptor = ValidateClassDescriptor(newDescriptor);

            var cls = FindClass(oldDescriptor) ?? throw new KeyNotFoundException($"Class not found: {oldDescriptor}");
            if (string.Equals(oldDescriptor, newDescriptor, StringComparison.Ordinal))
                return;

            if (FindClass(newDescriptor) is not null)
                throw new InvalidOperationException($"A class already exists with descriptor {newDescriptor}.");

            cls.Type = new DexType(newDescriptor);

            // Update references in supers and interfaces
            foreach (var c in Classes)
            {
                if (c.SuperClass?.Descriptor == oldDescriptor)
                    c.SuperClass = new DexType(newDescriptor);

                for (int i = 0; i < c.Interfaces.Count; i++)
                    if (c.Interfaces[i].Descriptor == oldDescriptor)
                        c.Interfaces[i] = new DexType(newDescriptor);
            }
        }

        #endregion

        #region IO

        /// <summary>Reads a DEX file from disk.</summary>
        public static DexFile ReadFrom(string path)
        {
            path = Guard.NotNullOrWhiteSpace(path, nameof(path));
            using var fs = File.OpenRead(path);
            return ReadFrom(fs);
        }

        /// <summary>Reads a DEX file from a stream.</summary>
        public static DexFile ReadFrom(Stream stream)
        {
            var reader = new IO.DexReader();
            return reader.Read(Guard.NotNull(stream, nameof(stream)));
        }

        /// <summary>Reads a DEX file from a byte array.</summary>
        public static DexFile ReadFrom(byte[] bytes)
        {
            using var ms = new MemoryStream(Guard.NotNull(bytes, nameof(bytes)));
            return ReadFrom(ms);
        }

        /// <summary>Writes this DEX file to disk.</summary>
        public void WriteTo(string path)
        {
            path = Guard.NotNullOrWhiteSpace(path, nameof(path));
            using var fs = File.Create(path);
            WriteTo(fs);
        }

        /// <summary>Writes this DEX file to a stream.</summary>
        public void WriteTo(Stream stream)
        {
            var writer = new IO.DexWriter();
            writer.Write(this, Guard.NotNull(stream, nameof(stream)));
        }

        /// <summary>Serializes this DEX file to a byte array.</summary>
        public byte[] ToBytes()
        {
            using var ms = new MemoryStream();
            WriteTo(ms);
            return ms.ToArray();
        }

        /// <summary>Creates a new, empty DEX file with the given version.</summary>
        public static DexFile Create(string version = "035") => new() { Version = version };

        public override string ToString() =>
            $"DexFile v{Version} | {Classes.Count} classes";

        private static string NormalizeVersion(string version)
        {
            version = Guard.NotNullOrWhiteSpace(version, nameof(version)).Trim();
            Guard.Condition(version.Length == 3 && version.All(char.IsDigit), "DEX versions must be a three-digit string such as 035.", nameof(version));
            return version + '\0';
        }

        private static string ValidateClassDescriptor(string descriptor)
        {
            descriptor = Guard.NotNullOrWhiteSpace(descriptor, nameof(descriptor));
            Guard.Condition(descriptor.StartsWith("L", StringComparison.Ordinal) && descriptor.EndsWith(';'),
                "Class descriptors must be in JVM form, for example Lcom/example/Foo;.", nameof(descriptor));
            return descriptor;
        }

        private static string ValidateTypeDescriptor(string descriptor)
        {
            descriptor = Guard.NotNullOrWhiteSpace(descriptor, nameof(descriptor));
            return descriptor;
        }

        #endregion
    }
}
