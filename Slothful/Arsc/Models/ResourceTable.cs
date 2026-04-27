using Slothful.Arsc.Chunks;
using Slothful.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Models
{
    /// <summary>
    /// Top-level model representing the content of a parsed .arsc file.
    /// </summary>
    public sealed class ResourceTable
    {
        /// <summary>The global string pool (values).</summary>
        public StringPool GlobalStringPool { get; set; } = new();

        /// <summary>All packages defined in this resource table.</summary>
        public List<ResourcePackage> Packages { get; } = new();

        /// <summary>Finds a package by its numeric id.</summary>
        public ResourcePackage? FindPackage(byte id) => Packages.FirstOrDefault(p => p.Id == id);

        /// <summary>Finds a package by name.</summary>
        public ResourcePackage? FindPackage(string name)
        {
            name = Guard.NotNullOrWhiteSpace(name, nameof(name));
            return Packages.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
        }

        /// <summary>
        /// Looks up a resource by its 32-bit resource id.
        /// Returns all matching entries across all configurations.
        /// </summary>
        public IEnumerable<(ResourceType type, ResourceTypeConfig config, int entryIndex, ResourceEntry entry)>
            FindResource(uint resourceId)
        {
            byte packageId = (byte)((resourceId >> 24) & 0xFF);
            byte typeId = (byte)((resourceId >> 16) & 0xFF);
            ushort entryId = (ushort)(resourceId & 0xFFFF);

            var pkg = FindPackage(packageId);
            if (pkg is null) yield break;

            foreach (var type in pkg.Types.Where(t => t.Id == typeId))
            {
                foreach (var cfg in type.Configs)
                {
                    if (entryId < cfg.Entries.Count)
                    {
                        var entry = cfg.Entries[(int)entryId];
                        if (entry is not null)
                            yield return (type, cfg, entryId, entry);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Represents a single package inside a resource table (ResTable_package).
    /// </summary>
    public sealed class ResourcePackage
    {
        /// <summary>Package numeric id (usually 0x7F for app, 0x01 for framework).</summary>
        public uint Id { get; set; }

        /// <summary>Package name (e.g. "com.example.app").</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Type string pool (contains type names like "string", "layout", etc.).</summary>
        public StringPool TypeStringPool { get; set; } = new();

        /// <summary>Key string pool (contains resource entry names).</summary>
        public StringPool KeyStringPool { get; set; } = new();

        /// <summary>All resource types in this package.</summary>
        public List<ResourceType> Types { get; } = new();

        /// <summary>Finds a type by its 1-based type id.</summary>
        public ResourceType? FindType(byte typeId) => Types.FirstOrDefault(t => t.Id == typeId);

        /// <summary>Finds a type by its string name.</summary>
        public ResourceType? FindType(string name)
        {
            name = Guard.NotNullOrWhiteSpace(name, nameof(name));
            return Types.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// Represents a resource type (e.g. "string", "drawable", "layout").
    /// </summary>
    public sealed class ResourceType
    {
        /// <summary>1-based type id.</summary>
        public byte Id { get; set; }

        /// <summary>Type name (e.g. "string").</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Flags per entry index from the TypeSpec chunk.
        /// Index corresponds to entry index; value is a bitmask of configuration flags.
        /// </summary>
        public List<uint> SpecFlags { get; } = new();

        /// <summary>All configurations for this type.</summary>
        public List<ResourceTypeConfig> Configs { get; } = new();
    }

    /// <summary>
    /// Represents a single configuration block (ResTable_type) for a resource type.
    /// </summary>
    public sealed class ResourceTypeConfig
    {
        /// <summary>The configuration qualifiers for this block.</summary>
        public ResConfig Config { get; set; } = new();

        /// <summary>
        /// Resource entries, indexed by entry id.
        /// Null entries represent NO_ENTRY (0xFFFFFFFF) slots.
        /// </summary>
        public List<ResourceEntry?> Entries { get; } = new();
    }
}
