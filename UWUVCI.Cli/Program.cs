using System;
using System.IO;
using UWUVCI.Application;

namespace UWUVCI.Cli
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                PrintUsage();
                return 2;
            }

            string command = args[0];
            try
            {
                switch (command)
                {
                    case "list":
                        return ListConsoles();
                    case "download":
                        return Download(args);
                    case "decrypt":
                        return Decrypt(args);
                    case "inject":
                        return Inject(args);
                    case "pack":
                        return Pack(args);
                    case "nintendont-config":
                        return NintendontConfigCui.Run(args);
                    case "help":
                        PrintUsage();
                        return 0;
                    default:
                        Console.Error.WriteLine("unknown command: " + command);
                        PrintUsage();
                        return 2;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("error: " + ex.Message);
                return 1;
            }
        }

        private static int ListConsoles()
        {
            foreach (var c in new[] { "nes", "snes", "n64", "gba", "nds", "tg16", "msx", "wii", "gc" })
                Console.WriteLine(c);
            return 0;
        }

        private static int Download(string[] args)
        {
            string titleId = null, tkey = null, ckey = null;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--title-id": titleId = args[++i]; break;
                    case "--tkey": tkey = args[++i]; break;
                    case "--ckey": ckey = args[++i]; break;
                }
            }

            if (string.IsNullOrEmpty(titleId) || string.IsNullOrEmpty(ckey))
            {
                Console.Error.WriteLine("usage: uwuvci download --title-id <id> --ckey <common-key> [--tkey <title-key>]");
                return 2;
            }

            var ctx = CliComposition.CreateContext(Environment.CurrentDirectory, null, ckey, "settings");
            new UWUVCI.Application.Managed.WiiUCdnDownloader().DownloadBase(titleId, tkey ?? string.Empty, "download");
            new UWUVCI.Application.Managed.WiiUDecryptor().Decrypt(ckey, "download/" + titleId, "download/" + titleId + "/decrypted");
            Console.WriteLine("downloaded " + titleId + " -> download/" + titleId + "/decrypted");
            return 0;
        }

        private static int Inject(string[] args)
        {
            string console = null, rom = null, basePath = null, toolsPath = null, gctPath = null, gc2rom = null;
            bool force43 = false;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--console": console = args[++i]; break;
                    case "--rom": rom = args[++i]; break;
                    case "--base": basePath = args[++i]; break;
                    case "--tools": toolsPath = args[++i]; break;
                    case "--gct": gctPath = args[++i]; break;
                    case "--gc2rom": gc2rom = args[++i]; break;
                    case "--force-4-3": force43 = true; break;
                }
            }

            if (string.IsNullOrEmpty(console) || string.IsNullOrEmpty(rom) || string.IsNullOrEmpty(basePath))
            {
                Console.Error.WriteLine("usage: uwuvci inject --console <c> --rom <rom> --base <baseDir> [--tools <dir>] [--gct <path>] [--gc2rom <path>] [--force-4-3]");
                return 2;
            }

            if (string.IsNullOrEmpty(toolsPath))
                toolsPath = Path.Combine(Environment.CurrentDirectory, "tools");
            string tempPath = Path.Combine(Path.GetTempPath(), "uwuvci-" + console + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempPath);

            var ctx = CliComposition.CreateContext(Environment.CurrentDirectory, toolsPath, string.Empty, "settings");
            switch (console)
            {
                case "nes": case "snes":
                    InjectionOperations.NESSNES(ctx, rom, basePath, null, false);
                    break;
                case "n64":
                    InjectionOperations.InjectRom(ctx, basePath, rom, toolsPath);
                    break;
                case "gba":
                    InjectionOperations.GBA(ctx, rom, basePath, toolsPath, pokePatch: false, darkFilterOff: false);
                    break;
                case "nds":
                    InjectionOperations.NDS(ctx, rom, basePath, toolsPath);
                    break;
                case "tg16":
                    InjectionOperations.TG16(ctx, rom, basePath, toolsPath);
                    break;
                case "msx":
                    InjectionOperations.MSX(ctx, basePath, rom);
                    break;
                case "wii":
                    InjectionOperations.WII(ctx, rom, basePath, toolsPath, tempPath,
                        nkitFlag: false, regionfrii: false, regionfriius: false, regionfriijp: false,
                        dontTrim: false, index: 0, lr: false, patch: false, toPal: false,
                        removeDeflicker: false, removeDithering: false, halfVFilter: false,
                        gctPath);
                    break;
                case "gc":
                    InjectionOperations.GCN(ctx, rom, basePath, toolsPath, tempPath, rom,
                        dontTrim: false, force43, gc2rom);
                    break;
                default:
                    throw new NotSupportedException("console inject not yet wired: " + console);
            }
            Console.WriteLine("injected " + console + " from " + rom + " into " + basePath);
            return 0;
        }

        private static int Pack(string[] args)
        {
            string gameName = null, console = null, basePath = null, ckey = null;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--name": gameName = args[++i]; break;
                    case "--console": console = args[++i]; break;
                    case "--base": basePath = args[++i]; break;
                    case "--ckey": ckey = args[++i]; break;
                }
            }

            if (string.IsNullOrEmpty(console) || string.IsNullOrEmpty(basePath) || string.IsNullOrEmpty(ckey))
            {
                Console.Error.WriteLine("usage: uwuvci pack --name <n> --console <c> --base <dir> --ckey <common-key>");
                return 2;
            }

            string consoleTag = console == "gc" ? "GCN" : console.ToUpperInvariant();
            var ctx = CliComposition.CreateContext(Environment.CurrentDirectory, null, ckey, "settings");
            string outputPath = InjectionOperations.Packing(ctx, gameName ?? "NoName", consoleTag, basePath);
            Console.WriteLine("packed " + consoleTag + " -> " + outputPath);
            return 0;
        }

        private static int Decrypt(string[] args)
        {
            string dir = null, ckey = null;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--dir": dir = args[++i]; break;
                    case "--ckey": ckey = args[++i]; break;
                }
            }

            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(ckey))
            {
                Console.Error.WriteLine("usage: uwuvci decrypt --dir <dir> --ckey <common-key>");
                return 2;
            }

            string outDir = dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + ".decrypted";
            new UWUVCI.Application.Managed.WiiUDecryptor().Decrypt(ckey, dir, outDir);
            Console.WriteLine("decrypted " + dir + " -> " + outDir);
            return 0;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("uwuvci <command> [options]");
            Console.WriteLine("  list");
            Console.WriteLine("  download --title-id <id> --ckey <key> [--tkey <key>]");
            Console.WriteLine("  decrypt --dir <dir> --ckey <key>");
            Console.WriteLine("  inject --console <c> --rom <rom> --base <dir>");
            Console.WriteLine("  pack --name <n> --console <c> --base <dir> --ckey <key>");
            Console.WriteLine("  nintendont-config [--out <dir>]");
        }
    }
}
