using System;
using System.IO;
using System.IO.Compression;

namespace UWUVCI_AIO_WPF.Classes
{
    // Clean-room deflate/inflate for RPX deflated sections (flag 0x08000000): BE u32 size + deflate + BE u32 CRC.
    public static class RpxCompression
    {
        private const uint DeflatedFlag = 0x08000000;

        public static byte[] InflateSection(byte[] section)
        {
            if (section.Length < 8)
                throw new InvalidDataException("Section too small.");

            uint inflatedSize = ReadBeU32(section, 0);
            uint expectedCrc = ReadBeU32(section, 4);
            byte[] deflated = new byte[section.Length - 8];
            Buffer.BlockCopy(section, 8, deflated, 0, deflated.Length);

            byte[] inflated = InflateRawDeflate(deflated, (int)inflatedSize);
            if (Crc32(inflated) != expectedCrc)
                throw new InvalidDataException("CRC mismatch.");

            return inflated;
        }

        public static byte[] DeflateSection(byte[] inflated)
        {
            byte[] deflated = DeflateRaw(inflated);
            uint crc = Crc32(inflated);
            var output = new byte[8 + deflated.Length];
            WriteBeU32(output, 0, (uint)inflated.Length);
            WriteBeU32(output, 4, crc);
            Buffer.BlockCopy(deflated, 0, output, 8, deflated.Length);
            return output;
        }

        private static byte[] InflateRawDeflate(byte[] data, int expectedSize)
        {
            using var input = new MemoryStream(data);
            using var deflate = new DeflateStream(input, CompressionMode.Decompress);
            var output = new MemoryStream(expectedSize);
            deflate.CopyTo(output);
            if (output.Length != expectedSize)
                throw new InvalidDataException("Inflated size does not match header.");
            return output.ToArray();
        }

        private static byte[] DeflateRaw(byte[] data)
        {
            using var output = new MemoryStream();
            using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true))
                deflate.Write(data, 0, data.Length);
            return output.ToArray();
        }

        private static uint ReadBeU32(byte[] b, int o) =>
            (uint)(b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]);

        private static void WriteBeU32(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        private static uint Crc32(byte[] data)
        {
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in data)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++)
                    crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
            }
            return ~crc;
        }
    }
}
