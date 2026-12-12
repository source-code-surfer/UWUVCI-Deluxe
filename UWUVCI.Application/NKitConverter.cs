using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Nanook.NKit;

namespace UWUVCI.Application
{
    public static class NKitConverter
    {
        public static string ConvertToIso(string inputPath, string outputDirectory)
        {
            return Convert(inputPath, outputDirectory, "iso");
        }

        public static string ConvertToNkit(string inputPath, string outputDirectory, bool gameCube)
        {
            return Convert(inputPath, outputDirectory, gameCube ? "nkitiso" : "nkit.gcz");
        }

        private static string Convert(string inputPath, string outputDirectory, string format)
        {
            string outputDir = Path.Combine(outputDirectory, "nkit-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(outputDir);

            Action<string, LogLevel> consoleLog = (message, level) => { };
            AppSettings settings = new AppSettings("n", new Dictionary<string, string>
            {
                ["in"] = inputPath,
                ["task"] = "convert",
                ["out"] = outputDirectory,
                ["convert"] = format,
            });

            Log log = settings.GetLog(consoleLog);

            using (CancellationTokenSource cancel = new CancellationTokenSource())
            {
                SourceFile file = SourceFiles.Scan(settings.In, settings.R, settings.Arc, validOnly: true, log: log, cancel: cancel.Token).FirstOrDefault();
                if (file == null)
                    throw new InvalidOperationException("NKit could not open the disc image: " + inputPath);

                NKitTaskResults results = new NKitProcessor(settings, file, consoleLog).Process(cancel.Token);
                if (!string.IsNullOrWhiteSpace(results.ErrorMsg))
                    throw new InvalidOperationException("NKit convert failed: " + results.ErrorMsg);
            }

            string extension = format.Split(':')[0].TrimStart('.');
            return Directory.GetFiles(outputDir, "*." + extension, SearchOption.TopDirectoryOnly)
                .FirstOrDefault() ?? throw new InvalidOperationException("NKit produced no ." + extension + " output for " + inputPath);
        }
    }
}
