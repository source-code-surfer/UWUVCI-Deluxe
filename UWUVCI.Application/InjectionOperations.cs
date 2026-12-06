using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace UWUVCI.Application
{
    public sealed class WiiNfsConfig
    {
        public bool PassThrough { get; set; }
        public int InputIndex { get; set; }
        public bool LR { get; set; }
    }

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

        public static void RunWit(InjectionContext ctx, string toolsPath, string args)
        {
            string witExe = Path.Combine(toolsPath, "wit.exe");
            RunTool(ctx, "tool-wit", witExe, new[] { args }, ctx.Environment.CurrentDirectory, int.MaxValue);
        }

        public static void RunWitCopy(InjectionContext ctx, string toolsPath, string tempBase, string gameIso)
        {
            string witExe = Path.Combine(toolsPath, "wit.exe");
            RunTool(ctx, "tool-wit", witExe,
                new[] { BuildWitCopyArgs(tempBase, gameIso) },
                ctx.Environment.CurrentDirectory, int.MaxValue);
        }

        public static void RunWitExtract(InjectionContext ctx, string toolsPath, string gameIso, string tiktmdDir)
        {
            string witExe = Path.Combine(toolsPath, "wit.exe");
            RunTool(ctx, "tool-wit", witExe,
                new[] { BuildWitExtractArgs(gameIso, tiktmdDir) },
                ctx.Environment.CurrentDirectory, int.MaxValue);
        }

        public static void RunNfs2Iso2Nfs(InjectionContext ctx, string contentDir, string args)
        {
            string exe = Path.Combine(contentDir, "nfs2iso2nfs.exe");
            RunTool(ctx, "tool-nfs2iso2nfs", exe, new[] { args }, contentDir, int.MaxValue);
        }

        public static void WiiForwarderPrepare(InjectionContext ctx, string romPath, string toolPath, string tempPath, string baseZipName, string forwarderDolName)
        {
            PrepareWiiBase(ctx, toolPath, tempPath, baseZipName);

            string dst = Path.Combine(tempPath, "TempBase");
            byte[] header = new byte[4];
            using (var stream = ctx.FileSystem.OpenRead(romPath))
            {
                stream.Seek(0xC20, SeekOrigin.Begin);
                stream.ReadExactly(header, 0, 4);
            }
            string idHex = BitConverter.ToString(header).Replace("-", "");
            ctx.FileSystem.WriteAllBytes(Path.Combine(dst, "files", "title.txt"), System.Text.Encoding.ASCII.GetBytes(idHex));
            ctx.FileSystem.Copy(Path.Combine(toolPath, forwarderDolName), Path.Combine(dst, "sys", "main.dol"), true);
        }

        public static void WiiHomebrewPrepare(InjectionContext ctx, string romPath, string toolPath, string tempPath, string baseZipName)
        {
            PrepareWiiBase(ctx, toolPath, tempPath, baseZipName);
            string dst = Path.Combine(tempPath, "TempBase");
            ctx.FileSystem.Copy(romPath, Path.Combine(dst, "sys", "main.dol"), true);
        }

        private static void PrepareWiiBase(InjectionContext ctx, string toolPath, string tempPath, string baseZipName)
        {
            var fs = ctx.FileSystem;
            string zipLocation = Path.Combine(toolPath, baseZipName);
            ctx.Archive.ExtractToDirectory(zipLocation, tempPath);

            string src = Path.Combine(tempPath, "BASE");
            string dst = Path.Combine(tempPath, "TempBase");
            foreach (string file in fs.EnumerateFiles(src, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(src.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                fs.Copy(file, Path.Combine(dst, rel), true);
            }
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

        public static void NDS(InjectionContext ctx, string injectRomPath, string baseRomPath, string toolsPath)
        {
            string romName = ctx.Archive.FirstEntryContaining(Path.Combine(baseRomPath, "content", "0010", "rom.zip"), "WUP");
            if (string.IsNullOrEmpty(romName))
                throw new InvalidOperationException("ROM name not found in the zip archive.");

            string romPath = Path.Combine(ctx.Environment.CurrentDirectory, romName);
            if (ctx.FileSystem.FileExists(romPath))
                ctx.FileSystem.DeleteFile(romPath);
            string zipLocation = Path.Combine(baseRomPath, "content", "0010", "rom.zip");
            if (ctx.FileSystem.FileExists(zipLocation))
                ctx.FileSystem.DeleteFile(zipLocation);
            ctx.FileSystem.Copy(injectRomPath, romPath, true);

            if (ctx.InjectionConfig.DS_Layout)
            {
                ctx.ProgressReporter.ReportMessage("Adding additional DS layout screens...");
                string screensDir = Path.Combine(ctx.Environment.CurrentDirectory, "bin", "temp", "DSLayoutScreens");
                ctx.Archive.ExtractToDirectory(Path.Combine(toolsPath, "DSLayoutScreens.zip"), screensDir);
                FileSystemOperations.CopyDirectory(ctx.FileSystem, Path.Combine(screensDir, ctx.InjectionConfig.ST_Layout ? "Phatnom Hourglass" : "All"), baseRomPath, true);
            }

            if (ctx.InjectionConfig.Brightness != 80 || ctx.InjectionConfig.PixelArtUpscaler != 0)
            {
                ctx.ProgressReporter.ReportMessage("Updating configuration_cafe.json...");
                string config = Path.Combine(baseRomPath, "content", "0010", "configuration_cafe.json");
                ctx.JsonConfigStore.SetNestedInt(config, new[] { "configuration", "Display", "Brightness" }, ctx.InjectionConfig.Brightness);
                ctx.JsonConfigStore.SetNestedInt(config, new[] { "configuration", "Display", "PixelArtUpscaler" }, ctx.InjectionConfig.PixelArtUpscaler);
            }

            ctx.Archive.CreateFromFile(zipLocation, romPath, Path.GetFileName(romPath));
            ctx.FileSystem.DeleteFile(romPath);
            ctx.ProgressReporter.ReportProgress(80);
        }

        public static void GBA(InjectionContext ctx, string injectRomPath, string baseRomPath, string toolsPath, bool pokePatch, bool darkFilterOff)
        {
            bool delete = false;
            if (!new FileInfo(injectRomPath).Extension.Contains("gba"))
            {
                ctx.ProgressReporter.ReportMessage("Injecting GB/GBC ROM into goomba...");

                string goombaGbaPath = Path.Combine(toolsPath, "goomba.gba");
                string goombaMenuPath = Path.Combine(toolsPath, "goombamenu.gba");

                using (Stream output = ctx.FileSystem.OpenWrite(goombaMenuPath))
                {
                    using (Stream goomba = ctx.FileSystem.OpenRead(goombaGbaPath))
                        goomba.CopyTo(output);
                    using (Stream inject = ctx.FileSystem.OpenRead(injectRomPath))
                        inject.CopyTo(output);
                }

                ctx.ProgressReporter.ReportProgress(20);
                ctx.ProgressReporter.ReportMessage("Padding goomba ROM...");

                byte[] rom = new byte[33554432];
                using (Stream fs = ctx.FileSystem.OpenRead(goombaMenuPath))
                    ReadFully(fs, rom, (int)new FileInfo(goombaMenuPath).Length);

                string goombaPaddedPath = Path.Combine(toolsPath, "goombaPadded.gba");
                ctx.FileSystem.WriteAllBytes(goombaPaddedPath, rom);

                injectRomPath = goombaPaddedPath;
                delete = true;
                ctx.ProgressReporter.ReportProgress(40);
            }

            if (pokePatch)
            {
                ctx.ProgressReporter.ReportMessage("Applying PokePatch");
                ctx.FileSystem.Copy(injectRomPath, Path.Combine(ctx.Environment.CurrentDirectory, "bin", "temp", "rom.gba"), true);
                injectRomPath = Path.Combine(ctx.Environment.CurrentDirectory, "bin", "temp", "rom.gba");
                delete = true;
                ctx.ProgressReporter.ReportProgress(50);
            }

            RunTool(ctx, "tool-psb", Path.Combine(toolsPath, "psb.exe"), new[] { "\"" + Path.Combine(baseRomPath, "content", "alldata.psb.m") + "\"", "\"" + injectRomPath + "\"", "\"" + Path.Combine(baseRomPath, "content", "alldata.psb.m") + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
            ctx.ProgressReporter.ReportProgress(50);

            if (darkFilterOff)
            {
                string mArchiveExe = Path.Combine(toolsPath, "MArchiveBatchTool.exe");
                string allData = Path.Combine(baseRomPath, "content", "alldata.psb.m");
                RunTool(ctx, "tool-marchive-batch", mArchiveExe, new[] { "archive", "extract", "\"" + allData + "\"", "--codec", "zlib", "--seed", "MX8wgGEJ2+M47", "--keyLength", "80" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(55);

                string extracted = Path.Combine(baseRomPath, "content", "alldata.psb.m_extracted");
                var lastMod = ctx.FileSystem.EnumerateDirectories(extracted)
                    .Select(d => new DirectoryInfo(d))
                    .OrderByDescending(d => d.LastWriteTimeUtc)
                    .LastOrDefault();
                string titleprofPsbM = Path.Combine(lastMod.FullName, "config", "title_prof.psb.m");
                RunTool(ctx, "tool-marchive-batch", mArchiveExe, new[] { "m", "unpack", "\"" + titleprofPsbM + "\"", "zlib", "MX8wgGEJ2+M47", "80" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(60);

                string titleprofPsb = Path.Combine(lastMod.FullName, "config", "title_prof.psb");
                RunTool(ctx, "tool-marchive-batch", mArchiveExe, new[] { "psb", "deserialize", "\"" + titleprofPsb + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(65);

                string titleprofPsbJson = Path.Combine(lastMod.FullName, "config", "title_prof.psb.json");
                string modified = Path.Combine(lastMod.FullName, "config", "modified_title_prof.psb.json");
                ctx.JsonConfigStore.SetNestedInt(titleprofPsbJson, new[] { "root", "m2epi", "brightness" }, 1);
                ctx.FileSystem.DeleteFile(titleprofPsbJson);
                ctx.FileSystem.Copy(modified, titleprofPsbJson, true);

                RunTool(ctx, "tool-marchive-batch", mArchiveExe, new[] { "psb", "serialize", "\"" + titleprofPsbJson + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(70);

                RunTool(ctx, "tool-marchive-batch", mArchiveExe, new[] { "m", "pack", "\"" + titleprofPsb + "\"", "zlib", "MX8wgGEJ2+M47", "80" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(75);
                ctx.FileSystem.DeleteFile(titleprofPsbJson);

                RunTool(ctx, "tool-marchive-batch", mArchiveExe, new[] { "archive", "build", "--codec", "zlib", "--seed", "MX8wgGEJ2+M47", "--keyLength", "80", "\"" + extracted + "\"", "\"" + Path.Combine(baseRomPath, "content", "alldata") + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(90);
                ctx.FileSystem.DeleteDirectory(extracted, true);
                ctx.FileSystem.DeleteFile(Path.Combine(baseRomPath, "content", "alldata.psb"));
            }

            if (delete)
            {
                ctx.FileSystem.DeleteFile(injectRomPath);
                string goombamenu = Path.Combine(toolsPath, "goombamenu.gba");
                if (ctx.FileSystem.FileExists(goombamenu))
                    ctx.FileSystem.DeleteFile(goombamenu);
            }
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

        public static void ApplyCustomSettings(InjectionContext ctx, string baseRomPath, bool wideScreen, bool darkFilter)
        {
            string frameLayoutPath = Path.Combine(baseRomPath, "content", "FrameLayout.arc");
            byte[] archive = ctx.FileSystem.ReadAllBytes(frameLayoutPath);
            UWUVCI_AIO_WPF.Classes.N64FrameLayoutPatcher.Apply(archive, wideScreen, darkFilter);
            ctx.FileSystem.WriteAllBytes(frameLayoutPath, archive);
            ctx.ProgressReporter.ReportProgress(70);
        }

        public static void ApplyIniSettings(InjectionContext ctx, string baseRomPath, string toolsPath, string iniPath, byte[] iniBin)
        {
            ctx.ProgressReporter.ReportMessage("Copying INI...");
            string mainRomPath = ctx.FileSystem.EnumerateFiles(Path.Combine(baseRomPath, "content", "rom"), "*", SearchOption.TopDirectoryOnly).First();
            string mainIni = Path.Combine(baseRomPath, "content", "config", Path.GetFileName(mainRomPath) + ".ini");

            if (iniBin == null)
            {
                ctx.FileSystem.DeleteFile(mainIni);
                ctx.FileSystem.Copy(iniPath ?? Path.Combine(toolsPath, "blank.ini"), mainIni, true);
            }
            else
            {
                ctx.FileSystem.WriteAllBytes("custom.ini", iniBin);
                ctx.FileSystem.DeleteFile(mainIni);
                ctx.FileSystem.Copy("custom.ini", mainIni, true);
            }
        }

        public static void TG16(InjectionContext ctx, string injectRomPath, string baseRomPath, string toolsPath)
        {
            ctx.ProgressReporter.ReportMessage("Checking TG16 input...");
            if (ctx.FileSystem.DirectoryExists(injectRomPath))
            {
                FileSystemOperations.CopyDirectory(ctx.FileSystem, injectRomPath, "test", true);
                ctx.ProgressReporter.ReportMessage("Creating TurboCD Pkg...");
                RunTool(ctx, "tool-buildturbocdpcepkg", Path.Combine(toolsPath, "BuildTurboCDPcePkg.exe"), new[] { "test" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(70);
                ctx.FileSystem.DeleteDirectory("test", true);
            }
            else
            {
                ctx.ProgressReporter.ReportMessage("Creating Turbo16 Pkg...");
                RunTool(ctx, "tool-buildpcepkg", Path.Combine(toolsPath, "BuildPcePkg.exe"), new[] { "\"" + injectRomPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(70);
            }

            ctx.ProgressReporter.ReportMessage("Injecting ROM...");
            string pcePkg = Path.Combine(baseRomPath, "content", "pceemu", "pce.pkg");
            ctx.FileSystem.DeleteFile(pcePkg);
            ctx.FileSystem.Copy("pce.pkg", pcePkg, true);
            ctx.FileSystem.DeleteFile("pce.pkg");
            ctx.ProgressReporter.ReportProgress(80);
        }

        public static void NESSNES(InjectionContext ctx, string injectRomPath, string baseRomPath, string toolsPath, bool pixelPerfect)
        {
            string rpxFile = ctx.FileSystem.EnumerateFiles(Path.Combine(baseRomPath, "code"), "*.rpx", SearchOption.TopDirectoryOnly).First();
            ctx.ProgressReporter.ReportMessage("Decompressing RPX...");
            RPXCompOrDecomp(ctx, rpxFile, false, toolsPath);
            ctx.ProgressReporter.ReportProgress(20);

            if (pixelPerfect)
            {
                ctx.ProgressReporter.ReportMessage("Applying Pixel Perfect Patches...");
                RunTool(ctx, "tool-changeaspectratio", Path.Combine(toolsPath, "ChangeAspectRatio.exe"), new[] { "\"" + rpxFile + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                ctx.ProgressReporter.ReportProgress(30);
            }

            ctx.ProgressReporter.ReportMessage("Injecting ROM...");
            var result = ctx.ToolRunner.Run(new Ports.ToolInvocation
            {
                ToolId = "tool-retroinject",
                Executable = Path.Combine(toolsPath, "retroinject.exe"),
                Arguments = new[] { "\"" + rpxFile + "\"", "\"" + injectRomPath + "\"", "\"" + rpxFile + "\"" },
                WorkingDirectory = ctx.Environment.CurrentDirectory
            }, int.MaxValue);

            if (result.StandardError.Contains("is too large") || result.StandardOutput.Contains("is too large"))
            {
                ctx.ProgressReporter.ReportProgress(100);
                throw new InvalidOperationException("retro");
            }

            ctx.ProgressReporter.ReportProgress(70);
            RPXCompOrDecomp(ctx, rpxFile, true, toolsPath);
            ctx.ProgressReporter.ReportProgress(80);
        }

        public static void WriteMetaReservedFlag2(InjectionContext ctx, string metaXmlPath, string hexValue)
        {
            ctx.XmlConfigStore.SetElementText(metaXmlPath, "menu/reserved_flag2", hexValue);
        }

        public static string BuildNfs2Iso2NfsArgs(WiiNfsConfig cfg)
        {
            string pass = cfg.PassThrough ? "-passthrough " : string.Empty;
            string extra = BuildWiiExtraFlags(cfg.InputIndex, cfg.LR);
            return $"-enc -homebrew {extra}{pass}-iso game.iso";
        }

        public static string BuildWiiExtraFlags(int inputIndex, bool lr)
        {
            string extra = string.Empty;
            switch (inputIndex)
            {
                case 2: extra = "-horizontal "; break;
                case 3: extra = "-wiimote "; break;
                case 4: extra = "-instantcc "; break;
                case 5: extra = "-nocc "; break;
            }
            if (lr)
                extra += "-lrpatch ";
            return extra;
        }

        public static string BuildWitCopyArgs(string tempBase, string gameIso)
        {
            return $"copy \"{tempBase}\" --DEST \"{gameIso}\" -ovv --links --iso";
        }

        public static string BuildWitExtractArgs(string gameIso, string tiktmdDir)
        {
            return $"extract \"{gameIso}\" --psel data --files +tmd.bin --files +ticket.bin --DEST \"{tiktmdDir}\" -vv1";
        }

        public static string BuildWstrtPatchArgs(string mainDolPath, System.Collections.Generic.IEnumerable<string> gctFiles)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"patch \"{mainDolPath}\"");
            foreach (var gctFile in gctFiles)
                sb.Append($" --add-section \"{gctFile}\"");
            return sb.ToString();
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

        private static void ReadFully(Stream stream, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read == 0) break;
                offset += read;
            }
        }
    }
}
