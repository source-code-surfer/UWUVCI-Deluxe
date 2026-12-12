using System;

namespace UWUVCI_AIO_WPF.Classes
{
    /// <summary>
    /// Reimplementation of wii-vmc (Wii Video Mode Changer v2.2, Waninkoko) SMART patcher:
    /// flips the GXRenderModeObj video mode between NTSC and PAL in a main.dol.
    /// </summary>
    public static class WiiVideoModePatcher
    {
        private static readonly byte[] Pattern = { 0x02, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x28, 0x00, 0x00, 0x02, 0x80 };
        private static readonly byte[] PatternMask = { 0xFF, 0xFF, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0x00, 0xFF, 0xFF };

        public static void PatchNtscToPal(byte[] dol)
        {
            Patch(dol, true);
        }

        public static void PatchPalToNtsc(byte[] dol)
        {
            Patch(dol, false);
        }

        private static void Patch(byte[] dol, bool ntscToPal)
        {
            for (int i = 1; i <= dol.Length - Pattern.Length; i++)
            {
                if (!Matches(dol, i))
                    continue;

                byte mode = dol[i - 1];
                byte newMode;
                ushort width;
                ushort height;

                if (ntscToPal)
                {
                    switch (mode)
                    {
                        case 0x00: newMode = 0x14; width = 640; height = 480; break;
                        case 0x02: newMode = 0x16; width = 640; height = 480; break;
                        case 0x08: newMode = 0x04; width = 640; height = 528; break;
                        default: continue;
                    }
                }
                else
                {
                    switch (mode)
                    {
                        case 0x04: newMode = 0x08; width = 640; height = 480; break;
                        case 0x14: newMode = 0x00; width = 640; height = 480; break;
                        case 0x16: newMode = 0x02; width = 640; height = 480; break;
                        default: continue;
                    }
                }

                dol[i - 1] = newMode;
                dol[i] = (byte)(width >> 8);
                dol[i + 1] = (byte)width;
                dol[i + 2] = (byte)(height >> 8);
                dol[i + 3] = (byte)height;
            }
        }

        private static bool Matches(byte[] dol, int offset)
        {
            for (int j = 0; j < Pattern.Length; j++)
            {
                if ((dol[offset + j] & PatternMask[j]) != Pattern[j])
                    return false;
            }
            return true;
        }
    }
}
