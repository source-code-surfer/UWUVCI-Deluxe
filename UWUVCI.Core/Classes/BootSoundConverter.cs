using System;
using System.IO;
using NLayer;

namespace UWUVCI_AIO_WPF.Classes
{
    // MP3/WAV -> 16-bit stereo 48 kHz WAV, trimmed to 6 seconds. Replaces the
    // sox.exe invocation UWUVCI uses for boot sound conversion.
    public static class BootSoundConverter
    {
        private const int TargetRate = 48000;
        private const int TargetChannels = 2;
        private const double TrimSeconds = 6.0;

        public static void Convert(string inputPath, string outputPath)
        {
            var ext = Path.GetExtension(inputPath).ToLowerInvariant();
            float[] samples;
            int sourceRate;
            int sourceChannels;

            if (ext == ".mp3")
            {
                using var mf = new MpegFile(inputPath);
                sourceRate = mf.SampleRate;
                sourceChannels = mf.Channels;
                samples = ReadMpeg(mf);
            }
            else if (ext == ".wav")
            {
                (samples, sourceRate, sourceChannels) = ReadWav(inputPath);
            }
            else
            {
                throw new NotSupportedException("Only .mp3 and .wav boot sound inputs are supported.");
            }

            float[] mixed = sourceChannels == TargetChannels
                ? samples
                : DownmixToStereo(samples, sourceChannels);

            float[] resampled = sourceRate == TargetRate
                ? mixed
                : Resample(mixed, sourceRate, TargetRate);

            int trimFrames = (int)(TrimSeconds * TargetRate);
            int frameCount = Math.Min(resampled.Length / TargetChannels, trimFrames);
            if (resampled.Length / TargetChannels < trimFrames)
                frameCount = resampled.Length / TargetChannels;

            WriteWav(outputPath, resampled, frameCount, TargetChannels, TargetRate, 16);
        }

        private static float[] ReadMpeg(MpegFile mpeg)
        {
            int channels = mpeg.Channels;
            var buffer = new float[4096];
            using var ms = new MemoryStream();
            int read;
            while ((read = mpeg.ReadSamples(buffer, 0, buffer.Length)) > 0)
            {
                // NLayer emits interleaved float samples.
                byte[] bytes = new byte[read * channels * 4];
                Buffer.BlockCopy(buffer, 0, bytes, 0, bytes.Length);
                ms.Write(bytes, 0, bytes.Length);
            }
            return BytesToFloats(ms.ToArray());
        }

        private static (float[], int, int) ReadWav(string path)
        {
            using var fs = File.OpenRead(path);
            using var br = new BinaryReader(fs);
            if (new string(br.ReadChars(4)) != "RIFF") throw new InvalidDataException("Not a WAV file.");
            br.ReadInt32();
            if (new string(br.ReadChars(4)) != "WAVE") throw new InvalidDataException("Not a WAV file.");

            int format = 0, channels = 0, rate = 0, bits = 0, dataLen = 0;
            while (fs.Position < fs.Length)
            {
                string id = new string(br.ReadChars(4));
                int size = br.ReadInt32();
                if (id == "fmt ")
                {
                    format = br.ReadUInt16();
                    channels = br.ReadUInt16();
                    rate = br.ReadInt32();
                    br.ReadInt32();
                    br.ReadInt16();
                    bits = br.ReadUInt16();
                    if (size > 16) fs.Seek(size - 16, SeekOrigin.Current);
                }
                else if (id == "data")
                {
                    dataLen = size;
                    break;
                }
                else
                {
                    fs.Seek(size, SeekOrigin.Current);
                }
            }

            if (format != 1 || dataLen == 0)
                throw new InvalidDataException("Only PCM WAV is supported.");

            int bytesPerSample = bits / 8;
            int totalSamples = dataLen / bytesPerSample;
            var samples = new float[totalSamples];
            if (bytesPerSample == 2)
            {
                for (int i = 0; i < totalSamples; i++)
                    samples[i] = br.ReadInt16() / 32768f;
            }
            else if (bytesPerSample == 1)
            {
                for (int i = 0; i < totalSamples; i++)
                    samples[i] = (br.ReadByte() - 128) / 128f;
            }
            else if (bytesPerSample == 4)
            {
                for (int i = 0; i < totalSamples; i++)
                    samples[i] = br.ReadSingle();
            }
            else
            {
                throw new InvalidDataException($"Unsupported PCM bit depth: {bits}.");
            }

            return (samples, rate, channels);
        }

        private static float[] DownmixToStereo(float[] samples, int sourceChannels)
        {
            int frames = samples.Length / sourceChannels;
            var outSamples = new float[frames * 2];
            if (sourceChannels == 1)
            {
                for (int i = 0; i < frames; i++)
                {
                    outSamples[i * 2] = samples[i];
                    outSamples[i * 2 + 1] = samples[i];
                }
            }
            else
            {
                // Average across channels beyond stereo.
                for (int i = 0; i < frames; i++)
                {
                    float l = 0, r = 0;
                    for (int c = 0; c < sourceChannels; c++)
                        if (c % 2 == 0) l += samples[i * sourceChannels + c];
                        else r += samples[i * sourceChannels + c];
                    outSamples[i * 2] = l / ((sourceChannels + 1) / 2);
                    outSamples[i * 2 + 1] = r / (sourceChannels / 2);
                }
            }
            return outSamples;
        }

        private static float[] Resample(float[] samples, int fromRate, int toRate)
        {
            int frames = samples.Length / TargetChannels;
            double ratio = (double)fromRate / toRate;
            int outFrames = (int)(frames / ratio);
            var output = new float[outFrames * TargetChannels];
            for (int oi = 0; oi < outFrames; oi++)
            {
                double si = oi * ratio;
                int i0 = (int)si;
                int i1 = Math.Min(i0 + 1, frames - 1);
                double frac = si - i0;
                for (int c = 0; c < TargetChannels; c++)
                {
                    float a = samples[i0 * TargetChannels + c];
                    float b = samples[i1 * TargetChannels + c];
                    output[oi * TargetChannels + c] = (float)(a + (b - a) * frac);
                }
            }
            return output;
        }

        private static void WriteWav(string path, float[] samples, int frames, int channels, int rate, int bits)
        {
            int bytesPerSample = bits / 8;
            int dataLen = frames * channels * bytesPerSample;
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
            bw.Write(rate * channels * bytesPerSample);
            bw.Write((short)(channels * bytesPerSample));
            bw.Write((short)bits);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataLen);
            for (int i = 0; i < frames * channels; i++)
                bw.Write((short)(Math.Clamp(samples[i], -1f, 1f) * 32767f));
        }

        private static float[] BytesToFloats(byte[] bytes)
        {
            var floats = new float[bytes.Length / 4];
            Buffer.BlockCopy(bytes, 0, floats, 0, bytes.Length);
            return floats;
        }
    }
}
