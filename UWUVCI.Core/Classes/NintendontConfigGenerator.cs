using System;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    /// <summary>nincfg.bin generator; layout recovered from NintendontConfig's GenerateConfig_Click.</summary>
    public sealed class NintendontConfigOptions
    {
        public int VideoPatchFlags { get; set; }
        public int OptionsFlags { get; set; }
        public int ForceVideoMode { get; set; }
        public int VideoType { get; set; }
        public uint Language { get; set; } = 0xFFFFFFFF;
        public int MemcardBlocks { get; set; }
        public int VideoWidth { get; set; }
    }

    public static class NintendontConfigGenerator
    {
        public const int VideoPatchPal50 = 1;
        public const int VideoPatchPal60 = 2;
        public const int VideoPatchNtsc = 4;

        public const int FlagMemcardEmulation = 0x100;
        public const int FlagCheats = 0x801;
        public const int FlagDebugger = 0x1001;
        public const int FlagWiiuWidescreen = 0x2001;
        public const int FlagForceWidescreen = 0x4003;
        public const int FlagForceProgressive = 0x10004;
        public const int FlagAutoVideo = 0x20004;
        public const int FlagUnlockReadSpeed = 0x800004;
        public const int FlagOsReport = 0x100012;
        public const int FlagMemcardMulti = 0x200000;
        public const int FlagPal50Patch = 0x20;

        public static byte[] Generate(NintendontConfigOptions options)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("01070CF60000000800");
            sb.Append(options.VideoPatchFlags.ToString("X").PadLeft(2, '0'));
            sb.Append(options.OptionsFlags.ToString("X").PadLeft(6, '0'));
            sb.Append(options.ForceVideoMode.ToString("X").PadLeft(2, '0'));
            sb.Append("00");
            sb.Append(options.VideoType.ToString("X").PadLeft(2, '0'));
            sb.Append(options.Language.ToString("X").PadLeft(8, '0'));
            sb.Append(new string('0', 1040));
            sb.Append(options.MemcardBlocks.ToString("X").PadLeft(2, '0'));
            sb.Append(options.VideoWidth.ToString("X").PadLeft(2, '0'));
            sb.Append("0000");
            return HexToBytes(sb.ToString());
        }

        private static byte[] HexToBytes(string hex)
        {
            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }
    }
}
