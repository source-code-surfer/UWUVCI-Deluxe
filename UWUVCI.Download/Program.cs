using System;
using System.IO;
using UWUVCI.Application.Managed;

namespace UWUVCI.Download
{
    internal static class Program
    {
        // Keys come from the environment only; they are never committed or logged.
        private static readonly string CKey = Environment.GetEnvironmentVariable("UWUVCI_CKEY");
        private static readonly string TKey = Environment.GetEnvironmentVariable("UWUVCI_TKEY");

        private static int Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.Error.WriteLine("usage: uwuvci-download <title-id>");
                Console.Error.WriteLine("  UWUVCI_CKEY  Wii U common key (hex)");
                Console.Error.WriteLine("  UWUVCI_TKEY  title key (hex, optional if the CDN serves a cetk)");
                return 2;
            }

            if (string.IsNullOrWhiteSpace(CKey))
            {
                Console.Error.WriteLine("UWUVCI_CKEY is required.");
                return 2;
            }

            string titleId = args[0].Trim().ToLowerInvariant();
            string work = Path.Combine(Environment.CurrentDirectory, "uwuvci-download-" + titleId);
            string downloaded = Path.Combine(work, "download");
            string decrypted = Path.Combine(work, "decrypted");

            try
            {
                Console.WriteLine("Downloading title " + titleId + " from Nintendo CDN...");
                new WiiUCdnDownloader().DownloadBase(titleId, TKey ?? string.Empty, downloaded);

                Console.WriteLine("Decrypting to " + decrypted + "...");
                new WiiUDecryptor().Decrypt(CKey, Path.Combine(downloaded, titleId), decrypted);

                Console.WriteLine("Done. Decrypted base at " + decrypted);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Failed: " + ex);
                return 1;
            }
        }
    }
}
