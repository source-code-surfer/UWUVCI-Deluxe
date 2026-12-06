using System;
using System.IO;
using SkiaSharp;

namespace UWUVCI_AIO_WPF.Classes
{
    // Parity target: Easy2Convert png2tga/jpg2tga/bmp2tga/tga2png.
    public static class ImageConverters
    {
        public static void ToTga(string inputPath, string outputPath, int width, int height, int bpp)
        {
            using var input = File.OpenRead(inputPath);
            using var bitmap = SKBitmap.Decode(input);
            if (bitmap == null)
                throw new InvalidDataException("Unrecognized image: " + inputPath);

            using var resized = new SKBitmap(width, height);
            bitmap.ScalePixels(resized, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));

            int bytesPerPixel = bpp / 8;
            var bgra = new byte[width * height * bytesPerPixel];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var c = resized.GetPixel(x, y);
                    int o = (y * width + x) * bytesPerPixel;
                    bgra[o] = c.Blue;
                    bgra[o + 1] = c.Green;
                    bgra[o + 2] = c.Red;
                    if (bytesPerPixel == 4)
                        bgra[o + 3] = c.Alpha;
                }
            }

            File.WriteAllBytes(outputPath, Tga.Encode(width, height, bpp, bgra));
        }

        public static void TgaToPng(string inputPath, string outputPath)
        {
            byte[] tga = File.ReadAllBytes(inputPath);
            var info = Tga.ReadInfo(tga);
            int bytesPerPixel = info.Bpp / 8;
            int pixelOffset = 18 + tga[0];

            using var bitmap = new SKBitmap(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            for (int y = 0; y < info.Height; y++)
            {
                for (int x = 0; x < info.Width; x++)
                {
                    int o = pixelOffset + (y * info.Width + x) * bytesPerPixel;
                    byte b = tga[o];
                    byte g = tga[o + 1];
                    byte r = tga[o + 2];
                    byte a = bytesPerPixel == 4 ? tga[o + 3] : (byte)255;
                    bitmap.SetPixel(x, y, new SKColor(r, g, b, a));
                }
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var outStream = File.Create(outputPath);
            data.SaveTo(outStream);
        }
    }
}
