using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UWUVCI.Application;
using UWUVCI.Application.Ports;

namespace UWUVCI.Cli
{
    internal static class CliComposition
    {
        public static InjectionContext CreateContext(string cwd, string toolsPath, string ckey, string settingsDir)
        {
            return new InjectionContext(
                new CliFileSystem(),
                new CliToolRunner(),
                new CliDialogService(),
                new CliDownloader(),
                new CliClock(),
                new CliEnvironment(cwd),
                new CliSettingsProvider(settingsDir, ckey),
                new UWUVCI.Application.Managed.WiiUDecryptor(),
                new CliProgressReporter(),
                new CliPackageRunner(),
                new UWUVCI.Application.Managed.WiiUCdnDownloader(),
                new CliArchive(),
                new CliJsonConfigStore(),
                new CliInjectionConfigReader(),
                new CliXmlConfigStore(),
                new CliInteractiveToolRunner(new CliToolRunner()));
        }
    }

    internal sealed class CliFileSystem : IFileSystem
    {
        public bool FileExists(string path) => File.Exists(path);
        public bool DirectoryExists(string path) => Directory.Exists(path);
        public void CreateDirectory(string path) => Directory.CreateDirectory(path);
        public void DeleteDirectory(string path, bool recursive) => Directory.Delete(path, recursive);
        public void DeleteFile(string path) => File.Delete(path);
        public Stream OpenRead(string path) => File.OpenRead(path);
        public Stream OpenWrite(string path) => File.Create(path);
        public Stream OpenAppend(string path) => File.Open(path, FileMode.Append);
        public byte[] ReadAllBytes(string path) => File.ReadAllBytes(path);
        public void WriteAllBytes(string path, byte[] data) => File.WriteAllBytes(path, data);
        public void Copy(string source, string destination, bool overwrite) => File.Copy(source, destination, overwrite);
        public IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption options) => Directory.EnumerateFiles(path, searchPattern, options);
        public IEnumerable<string> EnumerateDirectories(string path) => Directory.EnumerateDirectories(path);
        public string GetCurrentDirectory() => Directory.GetCurrentDirectory();
        public long GetFileLength(string path) => new FileInfo(path).Length;
        public long GetAvailableFreeSpace(string path) => new DriveInfo(path).AvailableFreeSpace;
    }

    internal sealed class CliToolRunner : IToolRunner
    {
        public ToolResult Run(ToolInvocation invocation, int timeoutMs)
        {
            var psi = new ProcessStartInfo
            {
                FileName = invocation.Executable,
                Arguments = string.Join(" ", invocation.Arguments),
                WorkingDirectory = string.IsNullOrEmpty(invocation.WorkingDirectory) ? Directory.GetCurrentDirectory() : invocation.WorkingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            string stdout = p.StandardOutput.ReadToEnd();
            string stderr = p.StandardError.ReadToEnd();
            bool timedOut = !p.WaitForExit(timeoutMs);
            return new ToolResult { ExitCode = timedOut ? -1 : p.ExitCode, StandardOutput = stdout, StandardError = stderr, TimedOut = timedOut };
        }
    }

    internal sealed class CliDialogService : IDialogService
    {
        public void ShowError(DialogOptions options) => Console.Error.WriteLine("[error] " + options.Message);
        public void ShowWarning(DialogOptions options) => Console.Error.WriteLine("[warn] " + options.Message);
        public bool Confirm(DialogOptions options) => false;
        public DialogResult ShowOpenFileDialog(DialogOptions options) => new DialogResult();
        public DialogResult ShowFolderPicker(DialogOptions options) => new DialogResult();
    }

    internal sealed class CliDownloader : IDownloader
    {
        public string ResolveUrl(string toolId)
        {
            string manifestPath = FindManifest();
            if (manifestPath == null)
                return null;

            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifestPath));
            foreach (var tool in doc.RootElement.GetProperty("tools").EnumerateArray())
            {
                if (tool.GetProperty("id").GetString() != toolId)
                    continue;

                string platform = OperatingSystem.IsWindows() ? "win32" : (OperatingSystem.IsMacOS() ? "osx" : "linux-x64");
                if (tool.TryGetProperty("platform_artifacts", out var artifacts) &&
                    artifacts.TryGetProperty(platform, out var artifact))
                    return artifact.GetProperty("immutable_url").GetString();

                return tool.GetProperty("immutable_url").GetString();
            }
            return null;
        }

        private static string FindManifest()
        {
            foreach (string dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                string candidate = Path.Combine(dir, "manifest", "tool-manifest.json");
                if (File.Exists(candidate))
                    return candidate;
            }
            return null;
        }
        public void DownloadFile(string url, string destinationPath, IProgress<double> progress = null)
        {
            using var http = new System.Net.Http.HttpClient();
            byte[] data = http.GetByteArrayAsync(url).GetAwaiter().GetResult();
            File.WriteAllBytes(destinationPath, data);
        }
        public void DownloadString(string url, Action<string> onComplete, Action<Exception> onError)
        {
            try
            {
                onComplete(new System.Net.Http.HttpClient().GetStringAsync(url).GetAwaiter().GetResult());
            }
            catch (Exception ex)
            {
                onError(ex);
            }
        }
    }

    internal sealed class CliClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    internal sealed class CliEnvironment : IEnvironment
    {
        private readonly string _cwd;
        public CliEnvironment(string cwd) => _cwd = cwd;
        public bool IsNativeWindows => OperatingSystem.IsWindows();
        public string LocalApplicationDataPath => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public string CurrentDirectory => _cwd;
        public IReadOnlyDictionary<string, string> EnvironmentVariables
        {
            get
            {
                var d = new Dictionary<string, string>();
                foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
                    d[(string)e.Key] = (string)e.Value;
                return d;
            }
        }
        public string ExpandEnvironmentVariables(string path) => Environment.ExpandEnvironmentVariables(path);
    }

    internal sealed class CliSettingsProvider : ISettingsProvider
    {
        private readonly string _dir;
        private readonly string _ckey;
        public CliSettingsProvider(string dir, string ckey) { _dir = dir; _ckey = ckey; }
        public string OutPath => Path.Combine(_dir, "out");
        public string BasePath => Path.Combine(_dir, "base");
        public string Ckey => _ckey;
        public bool PathsSet => true;
    }

    internal sealed class CliProgressReporter : IProgressReporter
    {
        public void ReportMessage(string message) => Console.WriteLine(message);
        public void ReportProgress(int percent) => Console.WriteLine($"[{percent}%]");
    }

    internal sealed class CliPackageRunner : IPackageRunner
    {
        public void Pack(string inputDir, string outputPath, string encryptKey)
        {
            CNUSPACKER.Program.Main(new[] { "-in", inputDir, "-out", outputPath, "-encryptKeyWith", encryptKey });
        }
    }

    internal sealed class CliArchive : IArchive
    {
        public void ExtractToDirectory(string archivePath, string destinationDir) =>
            System.IO.Compression.ZipFile.ExtractToDirectory(archivePath, destinationDir);
        public void CreateFromFile(string archivePath, string sourceFile, string entryName)
        {
            using var stream = new FileStream(archivePath, FileMode.Create);
            using var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Create);
            System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(archive, sourceFile, entryName);
        }
        public string FirstEntryContaining(string archivePath, string substring)
        {
            using var zip = System.IO.Compression.ZipFile.OpenRead(archivePath);
            foreach (var entry in zip.Entries)
                if (entry.Name.Contains(substring)) return entry.Name;
            return null;
        }
    }

    internal sealed class CliJsonConfigStore : IJsonConfigStore
    {
        public string ReadAllText(string path) => File.ReadAllText(path);
        public void WriteAllText(string path, string content) => File.WriteAllText(path, content);
        public void SetNestedInt(string jsonPath, string[] segments, int value) { }
    }

    internal sealed class CliInjectionConfigReader : IInjectionConfigReader
    {
        public int Brightness => 80;
        public int PixelArtUpscaler => 0;
    }

    internal sealed class CliXmlConfigStore : IXmlConfigStore
    {
        public string ReadAllText(string path) => File.ReadAllText(path);
        public void WriteAllText(string path, string content) => File.WriteAllText(path, content);
        public void SetElementText(string xmlPath, string xpath, string value)
        {
            var doc = new System.Xml.XmlDocument();
            doc.Load(xmlPath);
            var node = doc.SelectSingleNode(xpath);
            if (node != null) { node.InnerText = value; doc.Save(xmlPath); }
        }
    }

    internal sealed class CliInteractiveToolRunner : IInteractiveToolRunner
    {
        private readonly IToolRunner _runner;
        public CliInteractiveToolRunner(IToolRunner runner) => _runner = runner;
        public ToolResult Run(ToolInvocation invocation, IReadOnlyList<InteractiveStep> steps, int timeoutMs) =>
            _runner.Run(invocation, timeoutMs);
    }
}
