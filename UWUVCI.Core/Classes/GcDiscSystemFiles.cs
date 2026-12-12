using System;
using System.IO;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    /// <summary>
    /// Reads the fixed-offset GameCube/Wii disc system area so the injector can
    /// build a fresh Nintendont/forwarder/homebrew base from the user's own disc
    /// instead of shipping a copied skeleton (BASE.zip).
    ///
    /// Layout (verified against a retail GameCube disc, Super Mario Sunshine):
    ///   0x0000 boot.bin     0x440 bytes  (disc header + boot code)
    ///   0x0440 bi2.bin      0x2000 bytes (debug monitor; region code at +0x18)
    ///   0x2440 apploader.img (header 0x20 + code + trailer)
    ///           total size = u32 big-endian at +0x10 of the apploader header
    /// </summary>
    public static class GcDiscSystemFiles
    {
        public const int BootBinOffset = 0x0000;
        public const int BootBinSize = 0x0440;
        public const int Bi2BinOffset = 0x0440;
        public const int Bi2BinSize = 0x2000;
        public const int ApploaderOffset = 0x2440;
        public const int ApploaderHeaderSize = 0x20;
        public const int ApploaderSizeFieldOffset = 0x10; // u32 BE, total apploader.img size
        public const int DiscHeaderSize = 0x100;          // header.bin = first 0x100 bytes
        public const int RegionCodeBi2Offset = 0x18;      // 0x458 (disc) - 0x440 (bi2.bin)
        public const int RegionBinSize = 0x20;            // region.bin = 32 bytes

        private static readonly byte[] SetupTxt =
            Encoding.ASCII.GetBytes("\ndisc-type = Wii\nimage-type = ISO\n");

        public static byte[] ReadSetupTxt() => (byte[])SetupTxt.Clone();

        public static int ReadApploaderSize(byte[] apploaderHeader)
        {
            if (apploaderHeader == null || apploaderHeader.Length < ApploaderHeaderSize)
                throw new ArgumentException("Apploader header must be at least 0x20 bytes.", nameof(apploaderHeader));

            int o = ApploaderSizeFieldOffset;
            return (apploaderHeader[o] << 24) | (apploaderHeader[o + 1] << 16) |
                   (apploaderHeader[o + 2] << 8) | apploaderHeader[o + 3];
        }

        public static void Extract(Stream disc, out byte[] bootBin, out byte[] bi2Bin,
            out byte[] apploader, out byte[] headerBin, out byte[] regionBin)
        {
            bootBin = Read(disc, BootBinOffset, BootBinSize);
            bi2Bin = Read(disc, Bi2BinOffset, Bi2BinSize);

            byte[] apploaderHeader = Read(disc, ApploaderOffset, ApploaderHeaderSize);
            apploader = Read(disc, ApploaderOffset, ReadApploaderSize(apploaderHeader));

            headerBin = new byte[DiscHeaderSize];
            Array.Copy(bootBin, headerBin, DiscHeaderSize);

            regionBin = new byte[RegionBinSize];
            Array.Copy(bi2Bin, RegionCodeBi2Offset, regionBin, 0, sizeof(uint));
        }

        private static byte[] Read(Stream disc, int offset, int size)
        {
            disc.Seek(offset, SeekOrigin.Begin);
            byte[] buffer = new byte[size];
            int read = 0;
            while (read < size)
            {
                int n = disc.Read(buffer, read, size - read);
                if (n == 0)
                    throw new EndOfStreamException($"Disc ended at offset 0x{offset + read:X} while reading {size} bytes.");
                read += n;
            }
            return buffer;
        }
    }
}
