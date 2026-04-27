using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Dexer.Models
{
    /// <summary> The 112-byte (0x70) fixed-size header at the start of every DEX file. 
    /// Fields map 1-to-1 onto the DEX binary layout documented in the AOSP spec. 
    /// </summary>
    internal sealed class DexHeader
    {
        #region Magic / Version

        public byte[] Magic { get; set; } = DexConstants.Magic.ToArray();
        public string Version { get; set; } = DexConstants.Version035;

        #endregion

        #region Integrity

        public uint Checksum { get; set; }
        public byte[] Sha1Signature { get; set; } = new byte[20];

        #endregion

        #region File Layout

        public uint FileSize { get; set; }
        public uint HeaderSize { get; set; } = DexConstants.HeaderSize;
        public uint EndianTag { get; set; } = DexConstants.Endian;

        #endregion

        #region Link

        public uint LinkSize { get; set; }
        public uint LinkOff { get; set; }

        #endregion

        #region Map

        public uint MapOff { get; set; }

        #endregion

        #region String IDs

        public uint StringIdsSize { get; set; }
        public uint StringIdsOff { get; set; }

        #endregion

        #region Type IDs

        public uint TypeIdsSize { get; set; }
        public uint TypeIdsOff { get; set; }

        #endregion

        #region Proto IDs

        public uint ProtoIdsSize { get; set; }
        public uint ProtoIdsOff { get; set; }

        #endregion

        #region Field IDs

        public uint FieldIdsSize { get; set; }
        public uint FieldIdsOff { get; set; }

        #endregion

        #region Method IDs

        public uint MethodIdsSize { get; set; }
        public uint MethodIdsOff { get; set; }

        #endregion

        #region Class Definitions

        public uint ClassDefsSize { get; set; }
        public uint ClassDefsOff { get; set; }

        #endregion

        #region Data Section

        public uint DataSize { get; set; }
        public uint DataOff { get; set; }

        #endregion
    }
}