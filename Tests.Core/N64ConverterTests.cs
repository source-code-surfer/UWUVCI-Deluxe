using System;
using System.IO;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private static void TestN64NormalizeZ64Identity()
        {
            var z64 = MakeZ64Rom();
            byte[] outRom = N64RomConverter.NormalizeToZ64(z64);
            Check(outRom.SequenceEqual(z64), "z64 input should be unchanged (identity).");
        }

        private static void TestN64NormalizeN64()
        {
            var z64 = MakeZ64Rom();
            // Build the little-endian (n64) form by reversing each 4-byte word.
            var n64 = new byte[z64.Length];
            for (int i = 0; i < z64.Length; i += 4)
            {
                n64[i] = z64[i + 3];
                n64[i + 1] = z64[i + 2];
                n64[i + 2] = z64[i + 1];
                n64[i + 3] = z64[i];
            }

            byte[] outRom = N64RomConverter.NormalizeToZ64(n64);
            Check(outRom.SequenceEqual(z64), "n64 input was not normalized to z64.");
            Check(N64RomConverter.NormalizeToZ64(outRom).SequenceEqual(z64), "normalized output was not idempotent.");
        }

        private static void TestN64NormalizeV64()
        {
            var z64 = MakeZ64Rom();
            // Build the v64 form: swap 16-bit pairs within each word.
            var v64 = new byte[z64.Length];
            for (int i = 0; i < z64.Length; i += 4)
            {
                v64[i] = z64[i + 1];
                v64[i + 1] = z64[i];
                v64[i + 2] = z64[i + 3];
                v64[i + 3] = z64[i + 2];
            }

            byte[] outRom = N64RomConverter.NormalizeToZ64(v64);
            Check(outRom.SequenceEqual(z64), "v64 input was not normalized to z64.");
        }

        private static void TestN64RejectsUnknown()
        {
            bool rejected = false;
            try { N64RomConverter.NormalizeToZ64(new byte[8] { 1, 2, 3, 4, 5, 6, 7, 8 }); }
            catch (InvalidDataException) { rejected = true; }
            Check(rejected, "Unknown ROM byte order was accepted.");
        }

        private static byte[] MakeZ64Rom()
        {
            // 8 words incl. the 0x80371240 header in big-endian order.
            var rom = new byte[32];
            rom[0] = 0x80; rom[1] = 0x37; rom[2] = 0x12; rom[3] = 0x40;
            for (int i = 4; i < rom.Length; i++) rom[i] = (byte)(i * 7);
            return rom;
        }
    }
}
