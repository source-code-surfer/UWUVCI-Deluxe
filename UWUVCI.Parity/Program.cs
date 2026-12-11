using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.Parity
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("usage: uwuvci-parity <tool> <input...>");
                Console.Error.WriteLine("  tool: retroinject | changeaspectratio | rpx-defcom -d|-c <in> <out>");
                return 2;
            }

            string tool = args[0];
            try
            {
                switch (tool)
                {
                    case "retroinject":
                        return RunRetroInject(args);
                    case "changeaspectratio":
                        return RunChangeAspectRatio(args);
                    case "rpx-defcom":
                        return RunRpxDefcom(args);
                    default:
                        Console.Error.WriteLine("unknown tool: " + tool);
                        return 2;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static int RunRetroInject(string[] args)
        {
            if (args.Length != 4) return Usage();
            var elf = File.ReadAllBytes(args[1]);
            var rom = File.ReadAllBytes(args[2]);
            byte[] output = RetroInject.Inject(elf, rom);
            File.WriteAllBytes(args[3], output);
            Console.WriteLine(Hash(output));
            return 0;
        }

        private static int RunChangeAspectRatio(string[] args)
        {
            if (args.Length < 4) return Usage();
            var data = File.ReadAllBytes(args[1]);
            string ratio = args[3];
            ChangeAspectRatio.Apply(data, ratio == "wide" ? "/w" : "");
            File.WriteAllBytes(args[2], data);
            Console.WriteLine(Hash(data));
            return 0;
        }

        private static int RunRpxDefcom(string[] args)
        {
            if (args.Length != 4) return Usage();
            bool decompress = args[1] == "-d";
            bool compress = args[1] == "-c";
            if (!decompress && !compress) return Usage();
            var input = File.ReadAllBytes(args[2]);
            byte[] output = decompress ? RpxCompression.Decompress(input) : RpxCompression.Compress(input);
            File.WriteAllBytes(args[3], output);
            Console.WriteLine(Hash(output));
            return 0;
        }

        private static int Usage()
        {
            Console.Error.WriteLine("usage: uwuvci-parity <tool> <input...>");
            return 2;
        }

        private static string Hash(byte[] data)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }
    }
}
