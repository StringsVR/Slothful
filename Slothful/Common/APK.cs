using Slothful.Arsc.IO;
using Slothful.Arsc.Models;
using Slothful.Dexer;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Text;

namespace Slothful.Common
{
    public class APK
    {
        internal Stream _apkStream;
        private ZipArchive apkArchive;

        public APK(Stream apkStream)
        {
            _apkStream = apkStream ?? throw new ArgumentNullException(nameof(apkStream));

            apkArchive = new ZipArchive(apkStream);
            if (apkArchive == null)
                throw new ArgumentNullException(nameof(apkArchive));
        }

        public List<DexFile> GetDexFiles()
        {
            List<DexFile> dexFiles = new List<DexFile>();

            foreach (var entry in apkArchive.Entries)
            {
                if (!entry.FullName.EndsWith(".dex"))
                    continue;

                using var entryStream = entry.Open();
                var ms = new MemoryStream();

                entryStream.CopyTo(ms);
                ms.Position = 0;

                dexFiles.Add(DexFile.ReadFrom(ms));
            }

            return dexFiles;
        }

        public ResourceTable GetResources()
        {
            using var entryStream = apkArchive.GetEntry("resources.arsc").Open();
            var ms = new MemoryStream();

            entryStream.CopyTo(ms);
            ms.Position = 0;

            return ArscReader.Read(ms);
        }
    }
}
