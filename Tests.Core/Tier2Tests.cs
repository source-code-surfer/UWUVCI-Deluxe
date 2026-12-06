using System;
using System.IO;
using UWUVCI_AIO_WPF.Classes;
using SkiaSharp;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private static void TestTgaRoundTrip()
        {
            // Build a 2x2 32-bit TGA, round-trip through info/encode, verify pixels.
            var expected = new byte[]
            {
                255, 0, 0, 255,     0, 255, 0, 255,
                0, 0, 255, 255,     255, 255, 255, 0
            };
            byte[] tga = Tga.Encode(2, 2, 32, expected);
            var info = Tga.ReadInfo(tga);
            Check(info.Width == 2 && info.Height == 2 && info.Bpp == 32, "TGA header round-trip is wrong.");

            int pixelOffset = 18 + tga[0];
            Check(HexEq(tga, pixelOffset, expected, 0, expected.Length), "TGA pixel data did not round-trip.");
            Check(Tga.Validate(tga) == string.Empty, "A valid TGA was rejected.");
        }

        private static void TestTgaValidateRejects()
        {
            var bad = new byte[18]; // too small, no pixel data
            bad[2] = 2;             // uncompressed true-color
            bad[12] = 4; bad[13] = 0;
            bad[14] = 4; bad[15] = 0;
            bad[16] = 32;
            string reason = Tga.Validate(bad);
            Check(!string.IsNullOrEmpty(reason), "An invalid TGA was accepted.");
        }

        private static void TestPngToTga()
        {
            string dir = Path.Combine(Path.GetTempPath(), "uwuvci-img-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string png = Path.Combine(dir, "in.png");
                using (var bmp = new SKBitmap(4, 4))
                {
                    bmp.Erase(new SKColor(255, 0, 0, 255));
                    using var image = SKImage.FromBitmap(bmp);
                    using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                    using var fs = File.Create(png);
                    data.SaveTo(fs);
                }

                string tga = Path.Combine(dir, "out.tga");
                ImageConverters.ToTga(png, tga, 8, 8, 32);

                var info = Tga.ReadInfo(File.ReadAllBytes(tga));
                Check(info.Width == 8 && info.Height == 8 && info.Bpp == 32, "png2tga resize/bpp is wrong.");
            }
            finally { Directory.Delete(dir, true); }
        }

        private static void TestTgaToPng()
        {
            string dir = Path.Combine(Path.GetTempPath(), "uwuvci-img-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string tgaPath = Path.Combine(dir, "in.tga");
                var pixels = new byte[2 * 2 * 4];
                for (int i = 0; i < pixels.Length; i += 4) { pixels[i] = 0; pixels[i + 1] = 0; pixels[i + 2] = 255; pixels[i + 3] = 255; }
                File.WriteAllBytes(tgaPath, Tga.Encode(2, 2, 32, pixels));

                string pngOut = Path.Combine(dir, "out.png");
                ImageConverters.TgaToPng(tgaPath, pngOut);
                Check(File.Exists(pngOut) && new FileInfo(pngOut).Length > 0, "tga2png produced no output.");

                using var bmp = SKBitmap.Decode(pngOut);
                Check(bmp != null && bmp.Width == 2 && bmp.Height == 2, "tga2png dimensions are wrong.");
            }
            finally { Directory.Delete(dir, true); }
        }

        private static void TestBootSoundWavConversion()
        {
            string dir = Path.Combine(Path.GetTempPath(), "uwuvci-snd-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string inWav = Path.Combine(dir, "in.wav");
                WriteTestWav(inWav, 44100, 1, 1.0); // 1s mono 44.1kHz

                string outWav = Path.Combine(dir, "out.wav");
                BootSoundConverter.Convert(inWav, outWav);

                Check(File.Exists(outWav) && new FileInfo(outWav).Length > 0, "boot sound conversion produced no output.");
                var (rate, channels, bits, frames) = ParseWavHeader(outWav);
                Check(rate == 48000, "output sample rate is not 48000.");
                Check(channels == 2, "output is not stereo.");
                Check(bits == 16, "output is not 16-bit.");
                Check(frames <= 48000 * 6, "output was not trimmed to 6 seconds.");
            }
            finally { Directory.Delete(dir, true); }
        }

        private static void WriteTestWav(string path, int rate, int channels, double seconds)
        {
            int frames = (int)(rate * seconds);
            int dataLen = frames * channels * 2;
            using var fs = File.Create(path);
            using var bw = new BinaryWriter(fs);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataLen);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)channels);
            bw.Write(rate);
            bw.Write(rate * channels * 2);
            bw.Write((short)(channels * 2));
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataLen);
            for (int i = 0; i < frames * channels; i++)
                bw.Write((short)((i % 100) * 3 - 150));
        }

        private static (int, int, int, int) ParseWavHeader(string path)
        {
            using var fs = File.OpenRead(path);
            using var br = new BinaryReader(fs);
            if (new string(br.ReadChars(4)) != "RIFF") throw new InvalidDataException("RIFF");
            br.ReadInt32();
            if (new string(br.ReadChars(4)) != "WAVE") throw new InvalidDataException("WAVE");
            int rate = 0, channels = 0, bits = 0, frames = 0;
            while (fs.Position < fs.Length)
            {
                string id = new string(br.ReadChars(4));
                int size = br.ReadInt32();
                if (id == "fmt ")
                {
                    br.ReadUInt16();
                    channels = br.ReadUInt16();
                    rate = br.ReadInt32();
                    br.ReadInt32(); br.ReadInt16();
                    bits = br.ReadUInt16();
                    if (size > 16) fs.Seek(size - 16, SeekOrigin.Current);
                }
                else if (id == "data")
                {
                    frames = size / (channels * (bits / 8));
                    break;
                }
                else
                {
                    fs.Seek(size, SeekOrigin.Current);
                }
            }
            return (rate, channels, bits, frames);
        }
    }
}
