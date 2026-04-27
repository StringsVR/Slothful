using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Text;

namespace Slothful.Common
{
    public class APKS
    {
        internal Stream _apksStream;
        private ZipArchive apksArchive;

        public APKS(Stream apksStream)
        {
            _apksStream = apksStream;

            apksArchive = new ZipArchive(apksStream);
            if (apksArchive == null)
                throw new ArgumentNullException(nameof(apksArchive));
        }

        public List<APK> GetAPKs()
        {
            List<APK> APKs = new List<APK>();

            foreach(var entry in apksArchive.Entries)
            {
                if (entry.FullName.EndsWith(".apk", StringComparison.CurrentCultureIgnoreCase))
                {
                    using var entryStream = entry.Open();

                    var ms = new MemoryStream();
                    entryStream.CopyTo(ms);
                    ms.Position = 0;

                    APKs.Add(new APK(ms));
                }
            }

            return APKs;
        }
    }
}
