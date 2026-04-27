using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Models
{
    /// <summary>Screen orientation values.</summary>
    public enum Orientation : byte { Any = 0, Port = 1, Land = 2, Square = 3 }

    /// <summary>Touchscreen type values.</summary>
    public enum Touchscreen : byte { Any = 0, NoTouch = 1, Stylus = 2, Finger = 3 }

    /// <summary>UI mode — night mode component.</summary>
    public enum NightMode : byte { Any = 0, NotNight = 1, Night = 2 }

    /// <summary>Layout direction.</summary>
    public enum LayoutDir : byte { Any = 0, LTR = 1, RTL = 2 }

    /// <summary>
    /// Represents the full set of resource configuration qualifiers (ResTable_config).
    /// This mirrors the C struct in Android's ResourceTypes.h.
    /// </summary>
    public sealed class ResConfig
    {
        /// <summary>Two-letter ISO-639-1 language code (e.g. "en").</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Two-letter ISO-3166-1 region code (e.g. "US").</summary>
        public string Region { get; set; } = string.Empty;

        /// <summary>Screen size bucket (small/normal/large/xlarge).</summary>
        public byte ScreenLayoutSize { get; set; }

        /// <summary>Screen long/not-long.</summary>
        public byte ScreenLayoutLong { get; set; }

        /// <summary>Layout direction (LTR/RTL).</summary>
        public LayoutDir LayoutDir { get; set; }

        /// <summary>Screen orientation.</summary>
        public Orientation Orientation { get; set; }

        /// <summary>Touchscreen type.</summary>
        public Touchscreen Touchscreen { get; set; }

        /// <summary>Screen DPI (0 = default/any).</summary>
        public ushort Density { get; set; }

        /// <summary>Keyboard type.</summary>
        public byte Keyboard { get; set; }

        /// <summary>Navigation type.</summary>
        public byte Navigation { get; set; }

        /// <summary>Input flags.</summary>
        public byte InputFlags { get; set; }

        /// <summary>Smallest screen width in dp (API 13+).</summary>
        public ushort SmallestScreenWidthDp { get; set; }

        /// <summary>Available screen width in dp.</summary>
        public ushort ScreenWidthDp { get; set; }

        /// <summary>Available screen height in dp.</summary>
        public ushort ScreenHeightDp { get; set; }

        /// <summary>Minimum SDK version.</summary>
        public ushort SdkVersion { get; set; }

        /// <summary>Minor SDK version (reserved, always 0).</summary>
        public ushort MinorVersion { get; set; }

        /// <summary>UI mode type.</summary>
        public byte UiModeType { get; set; }

        /// <summary>Night mode.</summary>
        public NightMode NightMode { get; set; }

        /// <summary>
        /// The raw bytes of the config as read from disk.
        /// When writing, if non-null these bytes are used verbatim (after updating
        /// the fields that <see cref="ArscWriter"/> knows about).
        /// </summary>
        public byte[]? RawBytes { get; set; }

        /// <summary>Size of this config block on disk.</summary>
        public uint Size { get; set; } = 32;

        /// <summary>Returns a human-readable qualifier string similar to Android resource folder names.</summary>
        public override string ToString()
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(Language))
            {
                sb.Append('-').Append(Language.Trim());
                if (!string.IsNullOrWhiteSpace(Region)) sb.Append("-r").Append(Region.Trim());
            }

            if (LayoutDir == LayoutDir.LTR) sb.Append("-ldltr");
            else if (LayoutDir == LayoutDir.RTL) sb.Append("-ldrtl");

            if (Orientation == Orientation.Port) sb.Append("-port");
            else if (Orientation == Orientation.Land) sb.Append("-land");

            if (Density > 0) sb.Append($"-{Density}dpi");
            if (SmallestScreenWidthDp > 0) sb.Append($"-sw{SmallestScreenWidthDp}dp");
            if (SdkVersion > 0) sb.Append($"-v{SdkVersion}");

            return sb.Length == 0 ? "(default)" : sb.ToString().TrimStart('-');
        }
    }
}
