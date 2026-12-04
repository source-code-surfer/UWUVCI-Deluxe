using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace UWUVCI.Application
{
    public static class InjectionOperations
    {
        public static string ExtractBase(InjectionContext ctx, string inputPath, string consoleName)
        {
            string customBases = Path.Combine(ctx.Settings.BasePath, "CustomBases");
            if (!ctx.FileSystem.DirectoryExists(customBases))
                ctx.FileSystem.CreateDirectory(customBases);

            string outputPath = Path.Combine(customBases, $"[{consoleName}] Custom");
            int i = 0;
            while (ctx.FileSystem.DirectoryExists(outputPath))
            {
                outputPath = Path.Combine(ctx.Settings.BasePath, $"[{consoleName}] Custom_{i}");
                i++;
            }
            ctx.DecryptRunner.Decrypt(ctx.Settings.Ckey, inputPath, outputPath);
            return outputPath;
        }

        public static void Clean(InjectionContext ctx, string tempPath)
        {
            if (ctx.FileSystem.DirectoryExists(tempPath))
                FileSystemOperations.DeleteDirectory(ctx.FileSystem, tempPath);
        }

        public static string Loadiine(InjectionContext ctx, string gameName, string gameConsole, string prodcode, string baseRomPath)
        {
            if (gameName == null || gameName == string.Empty) gameName = "NoName";
            gameName = gameName.Replace("|", " ");
            string clean = Regex.Replace(gameName, "[^a-zA-Z0-9 é -]", "");

            string outputPath = Path.Combine(ctx.Settings.OutPath, $"[LOADIINE][{gameConsole}] {clean} [{prodcode}]");
            int i = 0;
            while (ctx.FileSystem.DirectoryExists(outputPath))
            {
                outputPath = Path.Combine(ctx.Settings.OutPath, $"[LOADIINE][{gameConsole}] {clean} [{prodcode}]_{i}");
                i++;
            }

            FileSystemOperations.CopyDirectory(ctx.FileSystem, baseRomPath, outputPath, true);
            Clean(ctx, Path.Combine(ctx.Environment.CurrentDirectory, "bin", "temp"));
            return outputPath;
        }

        public static string Packing(InjectionContext ctx, string gameName, string gameConsole, string baseRomPath)
        {
            if (gameName == null || gameName == string.Empty) gameName = "NoName";
            string clean = Regex.Replace(gameName, "[^a-zA-Z0-9 -]", "").Replace("|", " ");

            string outputPath = Path.Combine(ctx.Settings.OutPath, $"[WUP][{gameConsole}] {clean}");
            int i = 0;
            while (ctx.FileSystem.DirectoryExists(outputPath))
            {
                outputPath = Path.Combine(ctx.Settings.OutPath, $"[WUP][{gameConsole}] {clean}_{i}");
                i++;
            }

            ctx.PackageRunner.Pack(baseRomPath, outputPath, ctx.Settings.Ckey);
            return outputPath;
        }

        public static void Download(InjectionContext ctx, string tempPath, string baseName, string titleId, string titleKey, bool isWiiOrGameCube)
        {
            if (ctx.FileSystem.DirectoryExists(tempPath))
                ctx.FileSystem.DeleteDirectory(tempPath, true);
            ctx.FileSystem.CreateDirectory(tempPath);

            ctx.DownloadProvider.DownloadBase(titleId, titleKey, Path.Combine(tempPath, "download"));

            string destination = Path.Combine(ctx.Settings.BasePath, baseName.Replace(":", ""));
            ctx.DecryptRunner.Decrypt(ctx.Settings.Ckey, Path.Combine(tempPath, "download", titleId), destination);

            if (isWiiOrGameCube)
            {
                foreach (string nfs in ctx.FileSystem.EnumerateFiles(Path.Combine(destination, "content"), "*.nfs", SearchOption.TopDirectoryOnly))
                    ctx.FileSystem.DeleteFile(nfs);
            }
        }

        public static void RunTool(InjectionContext ctx, string toolId, string executable, string[] args, string workingDirectory, int timeoutMs)
        {
            ctx.ToolRunner.Run(new Ports.ToolInvocation
            {
                ToolId = toolId,
                Executable = executable,
                Arguments = args,
                WorkingDirectory = workingDirectory
            }, timeoutMs);
        }

        public static void InjectRom(InjectionContext ctx, string baseRomPath, string injectRomPath, string toolsPath)
        {
            string mainRomPath = ctx.FileSystem.EnumerateFiles(Path.Combine(baseRomPath, "content", "rom"), "*", SearchOption.TopDirectoryOnly).First();
            ctx.ProgressReporter.ReportMessage("Injecting ROM...");
            RunTool(ctx, "tool-n64-converter", Path.Combine(toolsPath, "N64Converter.exe"), new[] { "\"" + injectRomPath + "\"", "\"" + mainRomPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
            ctx.ProgressReporter.ReportProgress(60);
        }

        public static void RPXCompOrDecomp(InjectionContext ctx, string rpxpath, bool comp, string toolsPath)
        {
            string prefix = comp ? "-c" : "-d";
            RunTool(ctx, "tool-wiiurpxtool", Path.Combine(toolsPath, "wiiurpxtool.exe"), new[] { prefix, "\"" + rpxpath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
        }

        public static void CopyBase(InjectionContext ctx, string baseRomPath, string baserom, string customPath)
        {
            if (ctx.FileSystem.DirectoryExists(baseRomPath))
                ctx.FileSystem.DeleteDirectory(baseRomPath, true);

            if (baserom == "Custom")
                FileSystemOperations.CopyDirectory(ctx.FileSystem, customPath, baseRomPath, true);
            else
                FileSystemOperations.CopyDirectory(ctx.FileSystem, Path.Combine(ctx.Settings.BasePath, baserom), baseRomPath, true);
        }

        public static void MSX(InjectionContext ctx, string baseRomPath, string injectRomPath)
        {
            string pkg = Path.Combine(baseRomPath, "content", "msx", "msx.pkg");
            const int HeaderSize = 0x580B3;

            ctx.ProgressReporter.ReportMessage("Reading Header from Base...");
            byte[] header = new byte[HeaderSize];
            using (var read = ctx.FileSystem.OpenRead(pkg))
                ReadFully(read, header);
            ctx.FileSystem.DeleteFile(pkg);

            ctx.ProgressReporter.ReportProgress(20);
            ctx.ProgressReporter.ReportMessage("Creating new PKG with read Header...");
            using (var write = ctx.FileSystem.OpenWrite(pkg))
                write.Write(header, 0, header.Length);

            ctx.ProgressReporter.ReportProgress(30);
            ctx.ProgressReporter.ReportMessage("Reading ROM content...");
            byte[] rom = ctx.FileSystem.ReadAllBytes(injectRomPath);

            ctx.ProgressReporter.ReportProgress(50);
            ctx.ProgressReporter.ReportMessage("Injecting ROM into new PKG...");
            using (var append = ctx.FileSystem.OpenAppend(pkg))
                append.Write(rom, 0, rom.Length);

            ctx.ProgressReporter.ReportProgress(80);
        }

        private static void ReadFully(Stream stream, byte[] buffer)
        {
            int offset = 0;
            while (offset < buffer.Length)
            {
                int read = stream.Read(buffer, offset, buffer.Length - offset);
                if (read == 0) break;
                offset += read;
            }
        }
    }
}
