using System;
using System.IO;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    // Uncompressed true-color TGA; BGR order, matching Easy2Convert --tga-compression=none.
    public static class Tga
    {
        private const byte IdLength = 0;
        private const byte ColorMapType = 0;
        private const byte DataTypeUncompressedTrueColor = 2;
        private const byte DescriptorTopLeft = 0x20;

        public sealed class Info
        {
            public int Width;
            public int Height;
            public int Bpp;
        }

        public static Info ReadInfo(byte[] tga)
        {
            if (tga == null || tga.Length < 18)
                throw new InvalidDataException("TGA is too small.");

            int colorMapType = tga[1];
            int dataType = tga[2];
            if (colorMapType != 0 || dataType != DataTypeUncompressedTrueColor)
                throw new InvalidDataException("Only uncompressed true-color TGA is supported.");

            int width = tga[12] | (tga[13] << 8);
            int height = tga[14] | (tga[15] << 8);
            int bpp = tga[16];
            if (bpp != 24 && bpp != 32)
                throw new InvalidDataException($"Unsupported TGA bpp: {bpp}.");

            return new Info { Width = width, Height = height, Bpp = bpp };
        }

        public static void Write(Stream output, int width, int height, int bpp, byte[] bgra)
        {
            int bytesPerPixel = bpp / 8;
            int expected = width * height * bytesPerPixel;
            if (bgra.Length < expected)
                throw new InvalidDataException("Pixel buffer is smaller than the declared image.");

            using var w = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);
            w.Write((byte)IdLength);
            w.Write((byte)ColorMapType);
            w.Write((byte)DataTypeUncompressedTrueColor);
            w.Write((byte)0); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
            w.Write((short)0); w.Write((short)0);
            w.Write((short)width); w.Write((short)height);
            w.Write((byte)bpp);
            w.Write((byte)DescriptorTopLeft);
            w.Write(bgra, 0, expected);
        }

        public static byte[] Encode(int width, int height, int bpp, byte[] bgra)
        {
            int header = 18;
            var output = new byte[header + width * height * (bpp / 8)];
            using var ms = new MemoryStream(output);
            Write(ms, width, height, bpp, bgra);
            return output;
        }

        // Token contract with tga_verify.exe: returns the size/depth reason string,
        // or empty when the TGA is structurally valid.
        public static string Validate(byte[] tga)
        {
            try
            {
                var info = ReadInfo(tga);
                int bytesPerPixel = info.Bpp / 8;
                int expected = 18 + info.Width * info.Height * bytesPerPixel;
                if (tga.Length < expected)
                    throw new InvalidDataException("width");
                return string.Empty;
            }
            catch (InvalidDataException ex)
            {
                return ex.Message;
            }
        }

        // Rebuilds a standards-compliant header, keeping the original pixel payload.
        public static byte[] Fixup(byte[] tga)
        {
            var info = ReadInfo(tga);
            int bytesPerPixel = info.Bpp / 8;
            int pixelBytes = info.Width * info.Height * bytesPerPixel;
            int pixelOffset = 18 + tga[0];
            if (tga.Length < pixelOffset + pixelBytes)
                throw new InvalidDataException("TGA pixel data is missing.");

            var output = new byte[18 + pixelBytes];
            using var ms = new MemoryStream(output);
            byte[] pixels = new byte[pixelBytes];
            Buffer.BlockCopy(tga, pixelOffset, pixels, 0, pixelBytes);
            Write(ms, info.Width, info.Height, info.Bpp, pixels);
            return output;
        }
    }
}
