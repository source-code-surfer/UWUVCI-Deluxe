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

        public static void WiiForwarderPrepare(InjectionContext ctx, string romPath, string toolPath, string tempPath, string sourceDiscPath, string forwarderDolName)
        {
            PrepareGcBase(ctx, sourceDiscPath, tempPath);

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

        public static void WiiHomebrewPrepare(InjectionContext ctx, string romPath, string toolPath, string tempPath, string sourceDiscPath)
        {
            PrepareGcBase(ctx, sourceDiscPath, tempPath);
            string dst = Path.Combine(tempPath, "TempBase");
            ctx.FileSystem.Copy(romPath, Path.Combine(dst, "sys", "main.dol"), true);
        }

        private static void PrepareGcBase(InjectionContext ctx, string sourceDiscPath, string tempPath)
        {
            var fs = ctx.FileSystem;
            string dst = Path.Combine(tempPath, "TempBase");
            if (fs.DirectoryExists(dst))
                fs.DeleteDirectory(dst, true);
            fs.CreateDirectory(Path.Combine(dst, "sys"));
            fs.CreateDirectory(Path.Combine(dst, "files"));
            fs.CreateDirectory(Path.Combine(dst, "disc"));

            using (Stream disc = fs.OpenRead(sourceDiscPath))
            {
                UWUVCI_AIO_WPF.Classes.GcDiscSystemFiles.Extract(disc, out byte[] bootBin, out byte[] bi2Bin,
                    out byte[] apploader, out byte[] headerBin, out byte[] regionBin);
                fs.WriteAllBytes(Path.Combine(dst, "sys", "boot.bin"), bootBin);
                fs.WriteAllBytes(Path.Combine(dst, "sys", "bi2.bin"), bi2Bin);
                fs.WriteAllBytes(Path.Combine(dst, "sys", "apploader.img"), apploader);
                fs.WriteAllBytes(Path.Combine(dst, "disc", "header.bin"), headerBin);
                fs.WriteAllBytes(Path.Combine(dst, "disc", "region.bin"), regionBin);
            }
            fs.WriteAllBytes(Path.Combine(dst, "setup.txt"), UWUVCI_AIO_WPF.Classes.GcDiscSystemFiles.ReadSetupTxt());
        }

        public static void InjectRom(InjectionContext ctx, string baseRomPath, string injectRomPath, string toolsPath)
        {
            string mainRomPath = ctx.FileSystem.EnumerateFiles(Path.Combine(baseRomPath, "content", "rom"), "*", SearchOption.TopDirectoryOnly).First();
            ctx.ProgressReporter.ReportMessage("Injecting ROM...");
            byte[] rom = ctx.FileSystem.ReadAllBytes(injectRomPath);
            byte[] normalized = UWUVCI_AIO_WPF.Classes.N64RomConverter.NormalizeToZ64(rom);
            ctx.FileSystem.WriteAllBytes(mainRomPath, normalized);
            ctx.ProgressReporter.ReportProgress(60);
        }

        public static void RPXCompOrDecomp(InjectionContext ctx, string rpxpath, bool comp, string toolsPath)
        {
            byte[] data = ctx.FileSystem.ReadAllBytes(rpxpath);
            byte[] output = comp ? UWUVCI_AIO_WPF.Classes.RpxCompression.Compress(data) : UWUVCI_AIO_WPF.Classes.RpxCompression.Decompress(data);
            ctx.FileSystem.WriteAllBytes(rpxpath, output);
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
                if (iniPath != null)
                    ctx.FileSystem.Copy(iniPath, mainIni, true);
                else
                    ctx.FileSystem.WriteAllBytes(mainIni, new byte[0]);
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
            string pcePkg = Path.Combine(baseRomPath, "content", "pceemu", "pce.pkg");
            byte[] pkg;
            ctx.ProgressReporter.ReportMessage("Checking TG16 input...");
            if (ctx.FileSystem.DirectoryExists(injectRomPath))
            {
                ctx.ProgressReporter.ReportMessage("Creating TurboCD Pkg...");
                var files = new System.Collections.Generic.Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                string hcdFileName = null;
                foreach (string f in ctx.FileSystem.EnumerateFiles(injectRomPath, "*", SearchOption.TopDirectoryOnly))
                {
                    string name = Path.GetFileName(f);
                    files[name] = ctx.FileSystem.ReadAllBytes(f);
                    if (hcdFileName == null && name.EndsWith(".hcd", StringComparison.OrdinalIgnoreCase))
                        hcdFileName = name;
                }
                if (hcdFileName == null)
                    throw new InvalidDataException("No .hcd file present.");
                string hcdText = System.Text.Encoding.ASCII.GetString(files[hcdFileName]);
                pkg = UWUVCI_AIO_WPF.Classes.BuildTurboCdPcePkg.Build(injectRomPath, files, hcdFileName, hcdText);
                ctx.ProgressReporter.ReportProgress(70);
            }
            else
            {
                ctx.ProgressReporter.ReportMessage("Creating Turbo16 Pkg...");
                byte[] romData = ctx.FileSystem.ReadAllBytes(injectRomPath);
                pkg = UWUVCI_AIO_WPF.Classes.BuildPcePkg.Build(romData, Path.GetFileName(injectRomPath));
                ctx.ProgressReporter.ReportProgress(70);
            }

            ctx.ProgressReporter.ReportMessage("Injecting ROM...");
            ctx.FileSystem.WriteAllBytes(pcePkg, pkg);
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
            try
            {
                byte[] rpx = ctx.FileSystem.ReadAllBytes(rpxFile);
                byte[] rom = ctx.FileSystem.ReadAllBytes(injectRomPath);
                ctx.FileSystem.WriteAllBytes(rpxFile, UWUVCI_AIO_WPF.Classes.RetroInject.Inject(rpx, rom));
            }
            catch (InvalidDataException ex) when (ex.Message.Contains("too large"))
            {
                ctx.ProgressReporter.ReportProgress(100);
                throw new InvalidOperationException("retro");
            }

            ctx.ProgressReporter.ReportProgress(70);
            RPXCompOrDecomp(ctx, rpxFile, true, toolsPath);
            ctx.ProgressReporter.ReportProgress(80);
        }

        public static void WII(InjectionContext ctx, string romPath, string baseRomPath, string toolsPath, string tempPath,
            bool nkitFlag, bool regionfrii, bool regionfriius, bool regionfriijp,
            bool dontTrim, int index, bool lr, bool patch, bool toPal,
            bool removeDeflicker, bool removeDithering, bool halfVFilter,
            string gctPath)
        {
            var fs = ctx.FileSystem;
            var witArgs = "";
            var dolPatch = removeDeflicker || removeDithering || halfVFilter;

            if (Path.GetExtension(romPath).Contains("iso"))
            {
                ctx.ProgressReporter.ReportMessage("Copying ROM...");
                fs.Copy(romPath, Path.Combine(tempPath, "pre.iso"), true);
                ctx.ProgressReporter.ReportProgress(15);
            }
            else if (nkitFlag || romPath.Contains("nkit") || Path.GetExtension(romPath).Contains("wbfs"))
            {
                witArgs = $"copy --source \"{romPath}\" --dest \"{Path.Combine(tempPath, "pre.iso")}\" -I";
                if (nkitFlag || romPath.Contains("nkit"))
                    ctx.ProgressReporter.ReportMessage("Converting NKIT to ISO");
                else
                    ctx.ProgressReporter.ReportMessage("Converting WBFS to ISO...");

                RunWit(ctx, toolsPath, witArgs);

                if (!Path.GetExtension(romPath).Contains("wbfs"))
                    if (!fs.FileExists(Path.Combine(toolsPath, "pre.iso")))
                        throw new Exception("nkit");

                ctx.ProgressReporter.ReportProgress(15);
            }

            ctx.ProgressReporter.ReportMessage("Trying to change the Manual...");
            byte[] chars = new byte[4];
            using (Stream fstrm = fs.OpenRead(Path.Combine(tempPath, "pre.iso")))
                ReadFully(fstrm, chars);
            string procod = UWUVCI_AIO_WPF.Helpers.CoreUtilities.ByteArrayToString(chars);
            string neededformanual = UWUVCI_AIO_WPF.Helpers.CoreUtilities.ToHex(procod);
            string metaXml = Path.Combine(baseRomPath, "meta", "meta.xml");
            WriteMetaReservedFlag2(ctx, metaXml, neededformanual);
            ctx.ProgressReporter.ReportProgress(25);

            if (regionfrii)
            {
                byte[] preIsoBytes = fs.ReadAllBytes(Path.Combine(tempPath, "pre.iso"));
                if (regionfriius)
                {
                    preIsoBytes[0x4E003] = 0x01;
                    Array.Copy(new byte[] { 0x80, 0x06, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80 }, 0, preIsoBytes, 0x4E010, 16);
                }
                else if (regionfriijp)
                {
                    preIsoBytes[0x4E003] = 0x00;
                    Array.Copy(new byte[] { 0x00, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80 }, 0, preIsoBytes, 0x4E010, 16);
                }
                else
                {
                    preIsoBytes[0x4E003] = 0x02;
                    Array.Copy(new byte[] { 0x80, 0x80, 0x80, 0x00, 0x03, 0x03, 0x04, 0x03, 0x00, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80 }, 0, preIsoBytes, 0x4E010, 16);
                }
                fs.WriteAllBytes(Path.Combine(tempPath, "pre.iso"), preIsoBytes);
            }

            var preIso = Path.Combine(tempPath, "pre.iso");

            if (dontTrim)
            {
                witArgs = $"extract \"{preIso}\" --DEST \"{Path.Combine(tempPath, "TEMP")}\" --psel data -vv1";
                ctx.ProgressReporter.ReportMessage("Prepping ROM...");
            }
            else
            {
                witArgs = $"extract \"{preIso}\" --DEST \"{Path.Combine(tempPath, "TEMP")}\" --psel WHOLE -vv1";
                ctx.ProgressReporter.ReportMessage("Trimming ROM...");
            }

            RunWit(ctx, toolsPath, witArgs);
            ctx.ProgressReporter.ReportProgress(30);

            PatchDolWii(ctx, toolsPath, tempPath, gctPath);

            if (dolPatch)
            {
                ctx.ProgressReporter.ReportMessage("Patching main.dol file");
                ctx.ProgressReporter.ReportProgress(33);

                var extractionFolder = Path.Combine(tempPath, "TEMP");
                var mainDolPath = fs.EnumerateFiles(extractionFolder, "main.dol", SearchOption.AllDirectories).FirstOrDefault();
                var output = Path.Combine(Path.GetDirectoryName(mainDolPath), "patched.dol");

                DeflickerDitheringRemover.ProcessFile(mainDolPath, output, removeDeflicker, removeDithering, halfVFilter);

                fs.DeleteFile(mainDolPath);
                fs.Copy(output, mainDolPath, true);
            }

            if (index == 4)
            {
                ctx.ProgressReporter.ReportMessage("Patching ROM (Force CC)...");

                var tikSteps = new System.Collections.Generic.List<Ports.InteractiveStep>
                {
                    new Ports.InteractiveStep { Input = string.Empty, SettleMs = 2000 }
                };

                ctx.InteractiveToolRunner.Run(new Ports.ToolInvocation
                {
                    ToolId = "tool-getexttypepatcher",
                    Executable = Path.Combine(toolsPath, "GetExtTypePatcher.exe"),
                    Arguments = new[] { "\"" + Path.Combine(tempPath, "TEMP", "DATA", "sys", "main.dol") + "\"", "-nc" },
                    WorkingDirectory = ctx.Environment.CurrentDirectory
                }, tikSteps, int.MaxValue);

                ctx.ProgressReporter.ReportProgress(35);
            }

            if (patch)
            {
                ctx.ProgressReporter.ReportMessage("Video Patching ROM...");

                string sysDir = Path.Combine(tempPath, "TEMP", "DATA", "sys");
                fs.Copy(Path.Combine(toolsPath, "wii-vmc.exe"), Path.Combine(sysDir, "wii-vmc.exe"), true);

                var steps = new System.Collections.Generic.List<Ports.InteractiveStep>
                {
                    new Ports.InteractiveStep { Input = "a", SettleMs = 1000 },
                    new Ports.InteractiveStep { Input = toPal ? "1" : "2", SettleMs = 2000 },
                    new Ports.InteractiveStep { Input = string.Empty, SettleMs = 2000 }
                };

                ctx.InteractiveToolRunner.Run(new Ports.ToolInvocation
                {
                    ToolId = "tool-wii-vmc",
                    Executable = "wii-vmc.exe",
                    Arguments = new[] { "main.dol" },
                    WorkingDirectory = sysDir
                }, steps, int.MaxValue);

                fs.DeleteFile(Path.Combine(sysDir, "wii-vmc.exe"));
                ctx.ProgressReporter.ReportProgress(40);
            }

            var tempFolder = Path.Combine(tempPath, "TEMP");

            if (dontTrim)
            {
                ctx.ProgressReporter.ReportMessage("Creating ISO from patched ROM...");
                witArgs = $"copy \"{tempFolder}\" --DEST \"{Path.Combine(tempPath, "game.iso")}\" -ovv --psel WHOLE --iso";
            }
            else
            {
                ctx.ProgressReporter.ReportMessage("Creating ISO from trimmed ROM...");
                witArgs = $"copy \"{tempFolder}\" --DEST \"{Path.Combine(tempPath, "game.iso")}\" -ovv --links --iso";
            }

            RunWit(ctx, toolsPath, witArgs);

            fs.DeleteDirectory(Path.Combine(tempPath, "TEMP"), true);
            fs.DeleteFile(Path.Combine(tempPath, "pre.iso"));

            ctx.ProgressReporter.ReportProgress(50);
            ctx.ProgressReporter.ReportMessage("Replacing TIK and TMD...");
            var gameIso = Path.Combine(tempPath, "game.iso");
            witArgs = $"extract \"{gameIso}\" --psel data --files +tmd.bin --files +ticket.bin --DEST \"{Path.Combine(tempPath, "TIKTMD")}\" -vv1";

            RunWit(ctx, toolsPath, witArgs);

            foreach (string sFile in fs.EnumerateFiles(Path.Combine(baseRomPath, "code"), "rvlt.*", SearchOption.TopDirectoryOnly))
                fs.DeleteFile(sFile);

            fs.Copy(Path.Combine(tempPath, "TIKTMD", "tmd.bin"), Path.Combine(baseRomPath, "code", "rvlt.tmd"), true);
            fs.Copy(Path.Combine(tempPath, "TIKTMD", "ticket.bin"), Path.Combine(baseRomPath, "code", "rvlt.tik"), true);
            fs.DeleteDirectory(Path.Combine(tempPath, "TIKTMD"), true);

            ctx.ProgressReporter.ReportProgress(60);
            ctx.ProgressReporter.ReportMessage("Injecting ROM...");

            foreach (string sFile in fs.EnumerateFiles(Path.Combine(baseRomPath, "content"), "*.nfs", SearchOption.TopDirectoryOnly))
                fs.DeleteFile(sFile);

            fs.Copy(Path.Combine(tempPath, "game.iso"), Path.Combine(baseRomPath, "content", "game.iso"), true);
            fs.DeleteFile(Path.Combine(tempPath, "game.iso"));
            fs.Copy(Path.Combine(toolsPath, "nfs2iso2nfs.exe"), Path.Combine(baseRomPath, "content", "nfs2iso2nfs.exe"), true);

            string extra = BuildWiiExtraFlags(index, lr);
            RunNfs2Iso2Nfs(ctx, Path.Combine(baseRomPath, "content"), $"-enc {extra}-iso game.iso");
            fs.DeleteFile(Path.Combine(baseRomPath, "content", "nfs2iso2nfs.exe"));
            fs.DeleteFile(Path.Combine(baseRomPath, "content", "game.iso"));
            ctx.ProgressReporter.ReportProgress(80);
        }

        public static void GCN(InjectionContext ctx, string romPath, string baseRomPath, string toolsPath, string tempPath, string sourceDiscPath,
            bool dontTrim, bool force, string gc2rom)
        {
            var fs = ctx.FileSystem;
            ctx.ProgressReporter.ReportMessage("Extracting Nintendont Base...");

            string firmwareSource = sourceDiscPath;
            if (sourceDiscPath.ToLower().Contains("nkit") || sourceDiscPath.ToLower().Contains("gcz"))
            {
                RunTool(ctx, "tool-converttoiso", Path.Combine(toolsPath, "ConvertToIso.exe"), new[] { "\"" + sourceDiscPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                firmwareSource = Path.Combine(ctx.Environment.CurrentDirectory, "out.iso");
                if (!fs.FileExists(firmwareSource))
                    throw new Exception("nkit");
            }
            PrepareGcBase(ctx, firmwareSource, tempPath);
            ctx.ProgressReporter.ReportProgress(20);
            ctx.ProgressReporter.ReportMessage("Applying Nintendont");
            if (force)
            {
                ctx.ProgressReporter.ReportMessage("Applying Nintendont force 4:3...");
                fs.Copy(Path.Combine(toolsPath, "nintendont_force.dol"), Path.Combine(tempPath, "TempBase", "sys", "main.dol"), true);
            }
            else
            {
                ctx.ProgressReporter.ReportMessage("Applying Nintendont...");
                fs.Copy(Path.Combine(toolsPath, "nintendont.dol"), Path.Combine(tempPath, "TempBase", "sys", "main.dol"), true);
            }
            ctx.ProgressReporter.ReportProgress(40);
            ctx.ProgressReporter.ReportMessage("Injecting GameCube Game into NintendontBase...");
            if (dontTrim)
            {
                if (romPath.ToLower().Contains("nkit.iso"))
                {
                    RunTool(ctx, "tool-converttoiso", Path.Combine(toolsPath, "ConvertToIso.exe"), new[] { "\"" + romPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                    if (!fs.FileExists(Path.Combine(toolsPath, "out.iso")))
                    {
                        throw new Exception("nkit");
                    }
                    fs.Copy(Path.Combine(toolsPath, "out.iso"), Path.Combine(tempPath, "TempBase", "files", "game.iso"), true);
                }
                else
                {
                    if (romPath.ToLower().Contains("gcz"))
                    {
                        RunTool(ctx, "tool-converttoiso", Path.Combine(toolsPath, "ConvertToIso.exe"), new[] { "\"" + romPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                        if (!fs.FileExists(Path.Combine(toolsPath, "out.iso")))
                        {
                            throw new Exception("nkit");
                        }
                        fs.Copy(Path.Combine(toolsPath, "out.iso"), Path.Combine(tempPath, "TempBase", "files", "game.iso"), true);
                    }
                    else
                    {
                        fs.Copy(romPath, Path.Combine(tempPath, "TempBase", "files", "game.iso"), true);
                    }
                }
            }
            else
            {
                if (romPath.ToLower().Contains("iso") || romPath.ToLower().Contains("gcm"))
                {
                    RunTool(ctx, "tool-converttonkit", Path.Combine(toolsPath, "ConvertToNKit.exe"), new[] { "\"" + romPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                    if (!fs.FileExists(Path.Combine(toolsPath, "out.nkit.iso")))
                    {
                        throw new Exception("nkit");
                    }
                    fs.Copy(Path.Combine(toolsPath, "out.nkit.iso"), Path.Combine(tempPath, "TempBase", "files", "game.iso"), true);
                }
                else
                {
                    if (romPath.ToLower().Contains("gcz"))
                    {
                        RunTool(ctx, "tool-converttonkit", Path.Combine(toolsPath, "ConvertToNKit.exe"), new[] { "\"" + romPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                        if (!fs.FileExists(Path.Combine(toolsPath, "out.nkit.iso")))
                        {
                            throw new Exception("nkit");
                        }
                        fs.Copy(Path.Combine(toolsPath, "out.nkit.iso"), Path.Combine(tempPath, "TempBase", "files", "game.iso"), true);
                    }
                    else
                    {
                        fs.Copy(romPath, Path.Combine(tempPath, "TempBase", "files", "game.iso"), true);
                    }
                }
            }

            if (gc2rom != "" && fs.FileExists(gc2rom))
            {
                if (dontTrim)
                {
                    if (gc2rom.Contains("nkit"))
                    {
                        RunTool(ctx, "tool-converttoiso", Path.Combine(toolsPath, "ConvertToIso.exe"), new[] { "\"" + gc2rom + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                        if (!fs.FileExists(Path.Combine(toolsPath, "out(Disc 1).iso")))
                        {
                            throw new Exception("nkit");
                        }
                        fs.Copy(Path.Combine(toolsPath, "out(Disc 1).iso"), Path.Combine(tempPath, "TempBase", "files", "disc2.iso"), true);
                    }
                    else
                    {
                        fs.Copy(gc2rom, Path.Combine(tempPath, "TempBase", "files", "disc2.iso"), true);
                    }
                }
                else
                {
                    if (gc2rom.ToLower().Contains("iso") || gc2rom.ToLower().Contains("gcm"))
                    {
                        RunTool(ctx, "tool-converttonkit", Path.Combine(toolsPath, "ConvertToNKit.exe"), new[] { "\"" + gc2rom + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                        if (!fs.FileExists(Path.Combine(toolsPath, "out(Disc 1).nkit.iso")))
                        {
                            throw new Exception("nkit");
                        }
                        fs.Copy(Path.Combine(toolsPath, "out(Disc 1).nkit.iso"), Path.Combine(tempPath, "TempBase", "files", "disc2.iso"), true);
                    }
                    else
                    {
                        if (romPath.ToLower().Contains("gcz"))
                        {
                            RunTool(ctx, "tool-converttonkit", Path.Combine(toolsPath, "ConvertToNKit.exe"), new[] { "\"" + romPath + "\"" }, ctx.Environment.CurrentDirectory, int.MaxValue);
                            if (!fs.FileExists(Path.Combine(toolsPath, "out(Disc 1).nkit.iso")))
                            {
                                throw new Exception("nkit");
                            }
                            fs.Copy(Path.Combine(toolsPath, "out(Disc 1).nkit.iso"), Path.Combine(tempPath, "TempBase", "files", "disc2.iso"), true);
                        }
                        else
                        {
                            fs.Copy(romPath, Path.Combine(tempPath, "TempBase", "files", "disc2.iso"), true);
                        }
                    }
                }
            }

            var args = $"copy \"{Path.Combine(tempPath, "TempBase")}\" --DEST \"{Path.Combine(tempPath, "game.iso")}\" -ovv --links --iso";
            RunWit(ctx, toolsPath, args);

            if (!fs.FileExists(Path.Combine(tempPath, "game.iso")))
            {
                throw new Exception("WII: An error occured while Creating the ISO");
            }

            romPath = Path.Combine(tempPath, "game.iso");
            ctx.ProgressReporter.ReportProgress(50);

            ctx.ProgressReporter.ReportMessage("Trying to save rom code...");
            byte[] chars = new byte[4];
            using (Stream fstrm = fs.OpenRead(Path.Combine(tempPath, "TempBase", "files", "game.iso")))
                ReadFully(fstrm, chars);
            string procod = UWUVCI_AIO_WPF.Helpers.CoreUtilities.ByteArrayToString(chars);
            string metaXml = Path.Combine(baseRomPath, "meta", "meta.xml");
            WriteMetaReservedFlag2(ctx, metaXml, UWUVCI_AIO_WPF.Helpers.CoreUtilities.ToHex(procod));
            fs.DeleteDirectory(Path.Combine(tempPath, "TempBase"), true);
            ctx.ProgressReporter.ReportProgress(55);

            ctx.ProgressReporter.ReportMessage("Replacing TIK and TMD...");

            args = $"extract \"{Path.Combine(tempPath, "game.iso")}\" --psel data --files +tmd.bin --files +ticket.bin --DEST \"{Path.Combine(tempPath, "TIKTMD")}\" -vv1";
            RunWit(ctx, toolsPath, args);

            foreach (string sFile in fs.EnumerateFiles(Path.Combine(baseRomPath, "code"), "rvlt.*", SearchOption.TopDirectoryOnly))
            {
                fs.DeleteFile(sFile);
            }
            fs.Copy(Path.Combine(tempPath, "TIKTMD", "tmd.bin"), Path.Combine(baseRomPath, "code", "rvlt.tmd"), true);
            fs.Copy(Path.Combine(tempPath, "TIKTMD", "ticket.bin"), Path.Combine(baseRomPath, "code", "rvlt.tik"), true);
            fs.DeleteDirectory(Path.Combine(tempPath, "TIKTMD"), true);
            ctx.ProgressReporter.ReportProgress(60);
            ctx.ProgressReporter.ReportMessage("Injecting ROM...");
            foreach (string sFile in fs.EnumerateFiles(Path.Combine(baseRomPath, "content"), "*.nfs", SearchOption.TopDirectoryOnly))
            {
                fs.DeleteFile(sFile);
            }
            fs.Copy(Path.Combine(tempPath, "game.iso"), Path.Combine(baseRomPath, "content", "game.iso"), true);
            fs.DeleteFile(Path.Combine(tempPath, "game.iso"));
            fs.Copy(Path.Combine(toolsPath, "nfs2iso2nfs.exe"), Path.Combine(baseRomPath, "content", "nfs2iso2nfs.exe"), true);

            RunNfs2Iso2Nfs(ctx, Path.Combine(baseRomPath, "content"), BuildNfs2Iso2NfsArgs(new WiiNfsConfig { PassThrough = true }));
            fs.DeleteFile(Path.Combine(baseRomPath, "content", "nfs2iso2nfs.exe"));
            fs.DeleteFile(Path.Combine(baseRomPath, "content", "game.iso"));
            ctx.ProgressReporter.ReportProgress(80);
        }

        private static void PatchDolWii(InjectionContext ctx, string toolsPath, string tempPath, string gctPath)
        {
            if (string.IsNullOrEmpty(gctPath))
                return;

            var fs = ctx.FileSystem;
            var extraction = Path.Combine(tempPath, "temp");

            ctx.ProgressReporter.ReportMessage("Patching main.dol with gct file");
            ctx.ProgressReporter.ReportProgress(27);

            fs.DeleteFile(Path.Combine(tempPath, "pre.iso"));

            var mainDolPath = fs.EnumerateFiles(extraction, "main.dol", SearchOption.AllDirectories).FirstOrDefault();

            PatchDol(ctx, toolsPath, "Wii", mainDolPath, gctPath);
        }

        private static void PatchDol(InjectionContext ctx, string toolsPath, string consoleName, string mainDolPath, string gctPath)
        {
            var filePaths = gctPath.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
            var convertedGctFiles = new System.Collections.Generic.List<string>();

            foreach (var path in filePaths)
            {
                string convertedPath = path;

                if (Path.GetExtension(path).Equals(".txt", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var (codes, gameId) = UWUVCI_AIO_WPF.Models.GctCode.ParseOcarinaOrDolphinTxtFile(path);
                        convertedPath = Path.ChangeExtension(path, ".gct");
                        UWUVCI_AIO_WPF.Models.GctCode.WriteGctFile(convertedPath, codes, gameId);
                        UWUVCI_AIO_WPF.Helpers.Logger.Log($"Converted {path} → {convertedPath} (Game ID: {gameId ?? "None"})");
                    }
                    catch (Exception ex)
                    {
                        UWUVCI_AIO_WPF.Helpers.Logger.Log($"ERROR: Failed to convert {path} - {ex.Message}");
                        continue;
                    }
                }

                convertedGctFiles.Add(convertedPath);
            }

            if (convertedGctFiles.Count == 0)
            {
                UWUVCI_AIO_WPF.Helpers.Logger.Log("ERROR: No valid GCT files available for patching.");
                return;
            }

            if (consoleName == "Wii")
            {
                var witArgs = BuildWstrtPatchArgs(mainDolPath, convertedGctFiles);
                RunTool(ctx, "tool-wstrt", Path.Combine(toolsPath, "wstrt.exe"), new[] { witArgs }, ctx.Environment.CurrentDirectory, int.MaxValue);
            }
            else
            {
                var dol = new UWUVCI_AIO_WPF.Classes.Dol();
                var allCodes = new System.Collections.Generic.List<UWUVCI_AIO_WPF.Models.GctCode>();

                foreach (var filePath in convertedGctFiles)
                    allCodes.AddRange(UWUVCI_AIO_WPF.Models.GctCode.LoadFromFile(filePath));

                dol.PatchDolFile(mainDolPath, allCodes);
            }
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
