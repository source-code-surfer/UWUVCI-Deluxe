using System;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.RegressionTests
{
    public static class NintendontConfigGeneratorTests
    {
        public static void Run()
        {
            byte[] cfg = NintendontConfigGenerator.Generate(new NintendontConfigOptions());

            Check(cfg.Length == 544, "nincfg.bin should be 544 bytes");
            Check(cfg[0] == 0x01 && cfg[1] == 0x07 && cfg[2] == 0x0C && cfg[3] == 0xF6, "magic prefix 01070CF6");
            Check(cfg[4] == 0x00 && cfg[5] == 0x00 && cfg[6] == 0x00 && cfg[7] == 0x08 && cfg[8] == 0x00, "prefix tail");

            byte[] patched = NintendontConfigGenerator.Generate(new NintendontConfigOptions
            {
                VideoPatchFlags = NintendontConfigGenerator.VideoPatchNtsc,
                OptionsFlags = NintendontConfigGenerator.FlagMemcardEmulation | NintendontConfigGenerator.FlagForceWidescreen,
                ForceVideoMode = 1,
                VideoType = 20,
                Language = 1,
                MemcardBlocks = 5,
                VideoWidth = 60,
            });

            Check(patched[9] == 0x04, "video patch byte (NTSC bit)");
            Check(patched[10] == 0x00 && patched[11] == 0x41 && patched[12] == 0x03, "options flags (memcard emu + force widescreen)");
            Check(patched[13] == 0x01, "force video mode byte");
            Check(patched[15] == 0x14, "video type byte (480p)");
            Check(patched[16] == 0x00 && patched[17] == 0x00 && patched[18] == 0x00 && patched[19] == 0x01, "language bytes (English)");
            Check(patched[540] == 0x05, "memcard blocks byte");
            Check(patched[541] == 0x3C, "video width byte (60)");
        }

        private static void Check(bool condition, string name)
        {
            if (!condition)
                throw new Exception("NintendontConfigGenerator test failed: " + name);
        }
    }
}
