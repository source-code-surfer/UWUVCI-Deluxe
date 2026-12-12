using System;
using System.IO;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.RegressionTests
{
    public static class GcDiscSystemFilesTests
    {
        public static void Run()
        {
            TestApploaderSizeParsing();
            TestExtractFromSyntheticDisc();
        }

        private static void TestApploaderSizeParsing()
        {
            byte[] header = new byte[GcDiscSystemFiles.ApploaderHeaderSize];
            var date = System.Text.Encoding.ASCII.GetBytes("2002/04/10");
            Array.Copy(date, header, date.Length);
            header[0x10] = 0x00; header[0x11] = 0x00; header[0x12] = 0x81; header[0x13] = 0x20;

            int size = GcDiscSystemFiles.ReadApploaderSize(header);
            Check(size == 0x8120, "apploader size should parse as 0x8120");
        }

        private static void TestExtractFromSyntheticDisc()
        {
            byte[] disc = new byte[0x20000];
            var gameId = System.Text.Encoding.ASCII.GetBytes("GMSE01");
            Array.Copy(gameId, 0, disc, 0, gameId.Length);
            disc[0x1C] = 0xC2; disc[0x1D] = 0x33; disc[0x1E] = 0x9F; disc[0x1F] = 0x3D;
            disc[0x458] = 0x00; disc[0x459] = 0x00; disc[0x45A] = 0x00; disc[0x45B] = 0x01;

            var date = System.Text.Encoding.ASCII.GetBytes("2002/04/10");
            Array.Copy(date, 0, disc, 0x2440, date.Length);
            disc[0x2450] = 0x00; disc[0x2451] = 0x00; disc[0x2452] = 0x01; disc[0x2453] = 0x00;
            for (int i = 0x2460; i < 0x2460 + 0x100; i++)
                disc[i] = (byte)(i & 0xFF);

            using (var ms = new MemoryStream(disc))
            {
                GcDiscSystemFiles.Extract(ms, out byte[] boot, out byte[] bi2, out byte[] app, out byte[] header, out byte[] region);

                Check(boot.Length == GcDiscSystemFiles.BootBinSize, "boot.bin size");
                Check(System.Text.Encoding.ASCII.GetString(boot, 0, 6) == "GMSE01", "boot.bin game id");
                Check(boot[0x1C] == 0xC2 && boot[0x1F] == 0x3D, "boot.bin magic");

                Check(bi2.Length == GcDiscSystemFiles.Bi2BinSize, "bi2.bin size");

                Check(app.Length == 0x100, "apploader.img size from header field");
                Check(app[0x20] == 0x60, "apploader.img body bytes");

                Check(header.Length == GcDiscSystemFiles.DiscHeaderSize, "header.bin size");
                Check(System.Text.Encoding.ASCII.GetString(header, 0, 6) == "GMSE01", "header.bin game id");

                Check(region.Length == GcDiscSystemFiles.RegionBinSize, "region.bin size");
                Check(region[0] == 0 && region[3] == 0x01, "region.bin region code");
            }
        }

        private static void Check(bool cond, string name)
        {
            if (!cond)
                throw new Exception("GcDiscSystemFiles test failed: " + name);
        }
    }
}
