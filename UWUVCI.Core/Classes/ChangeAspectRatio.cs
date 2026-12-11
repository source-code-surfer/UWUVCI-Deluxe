using System;

namespace UWUVCI_AIO_WPF.Classes
{
    // Clean-room port of the MIT-licensed andot/ChangeAspectRatio (Pascal) utility.
    public static class ChangeAspectRatio
    {
        private static readonly byte[] Tv = { 0x04, 0x38, 0x38, 0xE0, 0x07, 0x80, 0x90 };
        private static readonly byte[] Pad = { 0x39, 0x20, 0x03, 0x56, 0x38, 0x60 };

        private static readonly byte[] TvWide = { 0x04, 0x38, 0x38, 0xE0, 0x05, 0xA0, 0x90 };
        private static readonly byte[] PadWide = { 0x39, 0x20, 0x02, 0x80, 0x38, 0x60 };

        private static readonly byte[] NesTv = { 0x04, 0x38, 0x38, 0xE0, 0x09, 0x5F, 0x90 };
        private static readonly byte[] NesPad = { 0x39, 0x20, 0x04, 0x29, 0x38, 0x60 };

        private static readonly byte[] SnesTv = { 0x04, 0x38, 0x38, 0xE0, 0x08, 0xC0, 0x90 };
        private static readonly byte[] SnesPad = { 0x39, 0x20, 0x03, 0xE4, 0x38, 0x60 };

        public static void Apply(byte[] data, string aspectRatio)
        {
            int tvPos = IndexOf(data, Tv, 0);
            int padPos = LastIndexOf(data, Pad);
            if (tvPos < 0 || padPos < 0)
                return;

            bool wide = aspectRatio == "/w" || aspectRatio == "/W" || aspectRatio == "-w" || aspectRatio == "-W";
            if (wide)
            {
                Copy(TvWide, data, tvPos);
                Copy(PadWide, data, padPos);
                return;
            }

            bool isNes = data.Length >= 0x713 && data[0x710] == 'N' && data[0x711] == 'E' && data[0x712] == 'S';
            if (isNes)
            {
                Copy(NesTv, data, tvPos);
                Copy(NesPad, data, padPos);
            }
            else
            {
                Copy(SnesTv, data, tvPos);
                Copy(SnesPad, data, padPos);
            }
        }

        private static int IndexOf(byte[] data, byte[] pattern, int start)
        {
            for (int i = start; i + pattern.Length <= data.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < pattern.Length; j++)
                    if (data[i + j] != pattern[j]) { match = false; break; }
                if (match) return i;
            }
            return -1;
        }

        private static int LastIndexOf(byte[] data, byte[] pattern)
        {
            for (int i = data.Length - pattern.Length; i >= 0; i--)
            {
                bool match = true;
                for (int j = 0; j < pattern.Length; j++)
                    if (data[i + j] != pattern[j]) { match = false; break; }
                if (match) return i;
            }
            return -1;
        }

        private static void Copy(byte[] from, byte[] to, int offset)
        {
            Buffer.BlockCopy(from, 0, to, offset, from.Length);
        }
    }
}
