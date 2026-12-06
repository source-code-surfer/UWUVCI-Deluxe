using System;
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
                    case "inject":
                        return Inject(args);
                    case "pack":
                        return Pack(args);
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
            string console = null, rom = null, basePath = null;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--console": console = args[++i]; break;
                    case "--rom": rom = args[++i]; break;
                    case "--base": basePath = args[++i]; break;
                }
            }

            if (string.IsNullOrEmpty(console) || string.IsNullOrEmpty(rom) || string.IsNullOrEmpty(basePath))
            {
                Console.Error.WriteLine("usage: uwuvci inject --console <c> --rom <rom> --base <baseDir>");
                return 2;
            }

            var ctx = CliComposition.CreateContext(Environment.CurrentDirectory, null, string.Empty, "settings");
            switch (console)
            {
                case "nes": case "snes":
                    InjectionOperations.NESSNES(ctx, rom, basePath, null, false);
                    break;
                case "n64":
                    InjectionOperations.InjectRom(ctx, basePath, rom, null);
                    break;
                case "tg16":
                    InjectionOperations.TG16(ctx, rom, basePath, null);
                    break;
                case "msx":
                    InjectionOperations.MSX(ctx, basePath, rom);
                    break;
                default:
                    throw new NotSupportedException("console inject not yet wired: " + console);
            }
            Console.WriteLine("injected " + console + " from " + rom + " into " + basePath);
            return 0;
        }

        private static int Pack(string[] args)
        {
            string gameName = null, console = null, basePath = null;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--name": gameName = args[++i]; break;
                    case "--console": console = args[++i]; break;
                    case "--base": basePath = args[++i]; break;
                }
            }

            Console.Error.WriteLine("pack is not yet wired (needs a base + known-good fixture).");
            return 1;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("uwuvci <command> [options]");
            Console.WriteLine("  list");
            Console.WriteLine("  download --title-id <id> --ckey <key> [--tkey <key>]");
            Console.WriteLine("  inject --console <c> --rom <rom> --base <dir>");
            Console.WriteLine("  pack --name <n> --console <c> --base <dir>");
        }
    }
}
