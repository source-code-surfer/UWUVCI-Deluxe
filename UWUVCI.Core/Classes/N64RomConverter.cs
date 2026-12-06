using System;
using System.IO;

namespace UWUVCI_AIO_WPF.Classes
{
    // N64 ROM byte-order normalization: detects .z64/.n64/.v64 from the header magic
    // and converts to big-endian .z64, matching the N64Converter.exe contract
    // (N64Converter <rom> <base-rom-target>).
    public static class N64RomConverter
    {
        private static readonly byte[] MagicZ64 = { 0x80, 0x37, 0x12, 0x40 };
        private static readonly byte[] MagicN64 = { 0x40, 0x12, 0x37, 0x80 };
        private static readonly byte[] MagicV64 = { 0x37, 0x80, 0x40, 0x12 };

        public static byte[] NormalizeToZ64(byte[] rom)
        {
            if (rom == null || rom.Length < 4 || rom.Length % 4 != 0)
                throw new InvalidDataException("N64 ROM must be non-empty and word-aligned.");

            byte[] magic = { rom[0], rom[1], rom[2], rom[3] };
            if (StartsWith(magic, MagicZ64))
                return (byte[])rom.Clone();

            if (StartsWith(magic, MagicN64))
                return SwapWords(rom);

            if (StartsWith(magic, MagicV64))
                return ByteSwapWords(rom);

            throw new InvalidDataException("Unrecognized N64 ROM byte order.");
        }

        // n64 (little-endian words) -> z64 (big-endian words): reverse each 4-byte word.
        private static byte[] SwapWords(byte[] rom)
        {
            var output = new byte[rom.Length];
            for (int i = 0; i < rom.Length; i += 4)
            {
                output[i] = rom[i + 3];
                output[i + 1] = rom[i + 2];
                output[i + 2] = rom[i + 1];
                output[i + 3] = rom[i];
            }
            return output;
        }

        // v64 (byte-swapped 16-bit pairs) -> z64: reorder into proper big-endian words.
        private static byte[] ByteSwapWords(byte[] rom)
        {
            var output = new byte[rom.Length];
            for (int i = 0; i < rom.Length; i += 4)
            {
                output[i] = rom[i + 1];
                output[i + 1] = rom[i];
                output[i + 2] = rom[i + 3];
                output[i + 3] = rom[i + 2];
            }
            return output;
        }

        private static bool StartsWith(byte[] a, byte[] b)
        {
            for (int i = 0; i < b.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }
}
