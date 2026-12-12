using System;
using System.IO;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.Cli
{
    internal static class NintendontConfigCui
    {
        private static readonly string[] ForceVideoModes = { "None", "Force NTSC", "Force PAL60", "Force PAL50" };
        private static readonly int[] ForceVideoValues = { 0, 1, 5, 2 };
        private static readonly string[] VideoTypes = { "Auto", "Force 480i", "Force 480p", "Force 576i", "Force 576p" };
        private static readonly int[] VideoTypeValues = { 16, 20, 24, 17, 18 };
        private static readonly string[] Languages = { "Auto", "English", "German", "French", "Spanish", "Italian", "Dutch" };
        private static readonly uint[] LanguageValues = { 0xFFFFFFFF, 0, 1, 2, 3, 4, 5 };
        private static readonly string[] MemcardBlocks = { "Off", "59", "123", "251", "507", "1019" };

        public static int Run(string[] args)
        {
            string outDir = null;
            for (int i = 1; i < args.Length; i++)
                if (args[i] == "--out") outDir = args[++i];

            if (string.IsNullOrEmpty(outDir))
            {
                Console.Write("SD card drive or output folder: ");
                outDir = Console.ReadLine()?.Trim();
            }
            if (string.IsNullOrEmpty(outDir))
            {
                Console.Error.WriteLine("no output path given (use --out <dir>)");
                return 2;
            }

            int videoPatch = 0;
            int flags = 0;
            bool memcardMulti = false;
            bool pal50Patch = false;
            int forceVideoIdx = 0;
            int videoTypeIdx = 0;
            int languageIdx = 0;
            int blocksIdx = 0;
            int width = 0;

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("Nintendont config -> " + Path.Combine(outDir, "nincfg.bin"));
                Console.WriteLine("  1. Video patch ......... " + VideoPatchName(videoPatch));
                Console.WriteLine("  2. Memcard emulation ... " + OnOff((flags & NintendontConfigGenerator.FlagMemcardEmulation) != 0));
                Console.WriteLine("  3. Cheats .............. " + OnOff((flags & NintendontConfigGenerator.FlagCheats) != 0));
                Console.WriteLine("  4. Debugger ............ " + OnOff((flags & NintendontConfigGenerator.FlagDebugger) != 0));
                Console.WriteLine("  5. WiiU Widescreen ..... " + OnOff((flags & NintendontConfigGenerator.FlagWiiuWidescreen) != 0));
                Console.WriteLine("  6. Force Widescreen .... " + OnOff((flags & NintendontConfigGenerator.FlagForceWidescreen) != 0));
                Console.WriteLine("  7. Force Progressive ... " + OnOff((flags & NintendontConfigGenerator.FlagForceProgressive) != 0));
                Console.WriteLine("  8. Auto Video .......... " + OnOff((flags & NintendontConfigGenerator.FlagAutoVideo) != 0));
                Console.WriteLine("  9. Unlock Read Speed ... " + OnOff((flags & NintendontConfigGenerator.FlagUnlockReadSpeed) != 0));
                Console.WriteLine(" 10. OSReport ............ " + OnOff((flags & NintendontConfigGenerator.FlagOsReport) != 0));
                Console.WriteLine(" 11. Memcard multi ....... " + OnOff(memcardMulti));
                Console.WriteLine(" 12. PAL50 patch ......... " + OnOff(pal50Patch));
                Console.WriteLine(" 13. Force video mode .... " + ForceVideoModes[forceVideoIdx]);
                Console.WriteLine(" 14. Video type .......... " + VideoTypes[videoTypeIdx]);
                Console.WriteLine(" 15. Language ............ " + Languages[languageIdx]);
                Console.WriteLine(" 16. Memcard blocks ...... " + MemcardBlocks[blocksIdx]);
                Console.WriteLine(" 17. Video width ......... " + width);
                Console.WriteLine("  g. Generate nincfg.bin");
                Console.WriteLine("  q. Quit");
                Console.Write("> ");
                string key = Console.ReadLine()?.Trim().ToLowerInvariant();

                switch (key)
                {
                    case "1": videoPatch = CycleVideoPatch(videoPatch); break;
                    case "2": flags = Toggle(flags, NintendontConfigGenerator.FlagMemcardEmulation); break;
                    case "3": flags = Toggle(flags, NintendontConfigGenerator.FlagCheats); break;
                    case "4": flags = Toggle(flags, NintendontConfigGenerator.FlagDebugger); break;
                    case "5": flags = Toggle(flags, NintendontConfigGenerator.FlagWiiuWidescreen); break;
                    case "6": flags = Toggle(flags, NintendontConfigGenerator.FlagForceWidescreen); break;
                    case "7": flags = Toggle(flags, NintendontConfigGenerator.FlagForceProgressive); break;
                    case "8": flags = Toggle(flags, NintendontConfigGenerator.FlagAutoVideo); break;
                    case "9": flags = Toggle(flags, NintendontConfigGenerator.FlagUnlockReadSpeed); break;
                    case "10": flags = Toggle(flags, NintendontConfigGenerator.FlagOsReport); break;
                    case "11": memcardMulti = !memcardMulti; break;
                    case "12": pal50Patch = !pal50Patch; break;
                    case "13": forceVideoIdx = (forceVideoIdx + 1) % ForceVideoModes.Length; break;
                    case "14": videoTypeIdx = (videoTypeIdx + 1) % VideoTypes.Length; break;
                    case "15": languageIdx = (languageIdx + 1) % Languages.Length; break;
                    case "16": blocksIdx = (blocksIdx + 1) % MemcardBlocks.Length; break;
                    case "17":
                        Console.Write("Video width (0-255): ");
                        if (int.TryParse(Console.ReadLine(), out int w) && w >= 0 && w <= 255)
                            width = w;
                        break;
                    case "g":
                        var options = new NintendontConfigOptions
                        {
                            VideoPatchFlags = videoPatch,
                            OptionsFlags = flags | (memcardMulti ? NintendontConfigGenerator.FlagMemcardMulti : 0),
                            ForceVideoMode = ForceVideoValues[forceVideoIdx],
                            VideoType = VideoTypeValues[videoTypeIdx] | (pal50Patch ? NintendontConfigGenerator.FlagPal50Patch : 0),
                            Language = LanguageValues[languageIdx],
                            MemcardBlocks = blocksIdx,
                            VideoWidth = width,
                        };
                        Directory.CreateDirectory(outDir);
                        File.WriteAllBytes(Path.Combine(outDir, "nincfg.bin"), NintendontConfigGenerator.Generate(options));
                        Console.WriteLine("wrote " + Path.Combine(outDir, "nincfg.bin"));
                        return 0;
                    case "q":
                        return 0;
                }
            }
        }

        private static int Toggle(int flags, int flag) => flags ^ flag;

        private static int CycleVideoPatch(int current)
        {
            if (current == 0) return NintendontConfigGenerator.VideoPatchPal50;
            if (current == NintendontConfigGenerator.VideoPatchPal50) return NintendontConfigGenerator.VideoPatchPal60;
            if (current == NintendontConfigGenerator.VideoPatchPal60) return NintendontConfigGenerator.VideoPatchNtsc;
            return 0;
        }

        private static string VideoPatchName(int patch)
        {
            switch (patch)
            {
                case NintendontConfigGenerator.VideoPatchPal50: return "PAL50";
                case NintendontConfigGenerator.VideoPatchPal60: return "PAL60";
                case NintendontConfigGenerator.VideoPatchNtsc: return "NTSC";
                default: return "Off";
            }
        }

        private static string OnOff(bool on) => on ? "ON" : "off";
    }
}
