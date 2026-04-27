using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Arsc.Chunks
{
    /// <summary>
    /// Chunk type identifiers used in the Android resource table binary format.
    /// </summary>
    public enum ChunkType : ushort
    {
        /// <summary>Null/unknown chunk.</summary>
        Null = 0x0000,
        /// <summary>StringPool chunk containing all string data.</summary>
        StringPool = 0x0001,
        /// <summary>Top-level ResourceTable chunk.</summary>
        Table = 0x0002,
        /// <summary>XML chunk (not used in .arsc).</summary>
        Xml = 0x0003,
        /// <summary>XML start namespace.</summary>
        XmlStartNamespace = 0x0100,
        /// <summary>XML end namespace.</summary>
        XmlEndNamespace = 0x0101,
        /// <summary>XML start element.</summary>
        XmlStartElement = 0x0102,
        /// <summary>XML end element.</summary>
        XmlEndElement = 0x0103,
        /// <summary>XML CDATA.</summary>
        XmlCdata = 0x0104,
        /// <summary>XML resource map.</summary>
        XmlResourceMap = 0x0180,
        /// <summary>Package chunk.</summary>
        TablePackage = 0x0200,
        /// <summary>Type spec chunk.</summary>
        TableTypeSpec = 0x0202,
        /// <summary>Type chunk containing resource entries.</summary>
        TableType = 0x0201,
        /// <summary>Library chunk for shared libraries.</summary>
        TableLibrary = 0x0203,
        /// <summary>Overlayable chunk.</summary>
        TableOverlayable = 0x0204,
        /// <summary>Overlayable policy chunk.</summary>
        TableOverlayablePolicy = 0x0205,
        /// <summary>Staged alias chunk.</summary>
        TableStagedAlias = 0x0206,
    }
}
