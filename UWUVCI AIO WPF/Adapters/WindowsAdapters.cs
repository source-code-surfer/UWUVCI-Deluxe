using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UWUVCI.Application.Ports;

namespace UWUVCI_AIO_WPF.Adapters
{
    public sealed class WindowsFileSystem : IFileSystem
    {
        public bool FileExists(string path) => File.Exists(path);
        public bool DirectoryExists(string path) => Directory.Exists(path);
        public void CreateDirectory(string path) => Directory.CreateDirectory(path);
        public void DeleteDirectory(string path, bool recursive) => Directory.Delete(path, recursive);
        public void DeleteFile(string path) => File.Delete(path);
        public Stream OpenRead(string path) => File.OpenRead(path);
        public Stream OpenWrite(string path) => new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        public Stream OpenAppend(string path) => new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.None);
        public byte[] ReadAllBytes(string path) => File.ReadAllBytes(path);
        public void WriteAllBytes(string path, byte[] data) => File.WriteAllBytes(path, data);
        public void Copy(string source, string destination, bool overwrite) => File.Copy(source, destination, overwrite);
        public IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption options) => Directory.EnumerateFiles(path, searchPattern, options);
        public IEnumerable<string> EnumerateDirectories(string path) => Directory.EnumerateDirectories(path);
        public string GetCurrentDirectory() => Directory.GetCurrentDirectory();
        public long GetFileLength(string path) => new FileInfo(path).Length;
        public long GetAvailableFreeSpace(string path) => new DriveInfo(Path.GetPathRoot(path) ?? path).AvailableFreeSpace;
    }

    public sealed class WindowsDownloader : IDownloader
    {
        public string ResolveUrl(string toolId) => null;

        public void DownloadFile(string url, string destinationPath, IProgress<double> progress = null)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException("Download blocked: no pinned URL for tool.");
            using var client = new System.Net.WebClient();
            client.DownloadFile(url, destinationPath);
        }

        public void DownloadString(string url, Action<string> onComplete, Action<Exception> onError)
        {
            try
            {
                using var client = new System.Net.WebClient();
                onComplete?.Invoke(client.DownloadString(url));
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
            }
        }
    }

    public sealed class WindowsToolRunner : IToolRunner
    {
        public ToolResult Run(ToolInvocation invocation, int timeoutMs)
        {
            var psi = new ProcessStartInfo
            {
                FileName = invocation.Executable,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = invocation.WorkingDirectory,
                CreateNoWindow = true
            };
            foreach (var arg in invocation.Arguments)
                psi.ArgumentList.Add(arg);

            using var process = new Process { StartInfo = psi };
            process.Start();
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            bool timedOut = !process.WaitForExit(timeoutMs);
            if (timedOut) { try { process.Kill(); } catch { } }

            return new ToolResult
            {
                ExitCode = timedOut ? -1 : process.ExitCode,
                StandardOutput = stdout,
                StandardError = stderr,
                TimedOut = timedOut
            };
        }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    public sealed class SystemEnvironment : IEnvironment
    {
        public bool IsNativeWindows => !Helpers.MacLinuxHelper.IsRunningUnderWineOrSimilar();
        public string LocalApplicationDataPath => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public string CurrentDirectory => Environment.CurrentDirectory;
        public IReadOnlyDictionary<string, string> EnvironmentVariables =>
            System.Environment.GetEnvironmentVariables()
                .Cast<System.Collections.DictionaryEntry>()
                .ToDictionary(e => (string)e.Key, e => (string)e.Value);
        public string ExpandEnvironmentVariables(string path) => Environment.ExpandEnvironmentVariables(path);
    }

    public sealed class DelegateProgressReporter : IProgressReporter
    {
        private readonly Action<string> onMessage;
        private readonly Action<int> onProgress;

        public DelegateProgressReporter(Action<string> onMessage, Action<int> onProgress)
        {
            this.onMessage = onMessage;
            this.onProgress = onProgress;
        }

        public void ReportMessage(string message) => onMessage?.Invoke(message);
        public void ReportProgress(int percent) => onProgress?.Invoke(percent);
    }

    public sealed class JsonSettingsProvider : ISettingsProvider
    {
        public string OutPath => Helpers.JsonSettingsManager.Settings.OutPath;
        public string BasePath => Helpers.JsonSettingsManager.Settings.BasePath;
        public string Ckey => Helpers.JsonSettingsManager.Settings.Ckey;
        public bool PathsSet => Helpers.JsonSettingsManager.Settings.PathsSet;
    }

    public sealed class CSharpDecryptRunner : IDecryptRunner
    {
        public void Decrypt(string cKey, string inputPath, string outputPath)
        {
            CSharpDecrypt.CSharpDecrypt.Decrypt(new string[] { cKey, inputPath, outputPath });
        }
    }

    public sealed class CNUSPACKERPackageRunner : IPackageRunner
    {
        public void Pack(string inputDir, string outputPath, string encryptKey)
        {
            var cmdLine = $"-in \"{inputDir}\" -out \"{outputPath}\" -encryptKeyWith {encryptKey}";
            var args = new System.Collections.Generic.List<string>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(cmdLine, @"(\"".+?\"")|(\S+)", System.Text.RegularExpressions.RegexOptions.Compiled))
                args.Add(m.Value.Trim('"'));
            CNUSPACKER.Program.Main(args.ToArray());
        }
    }

    public sealed class WiiUDownloaderProvider : IDownloadProvider
    {
        public void DownloadBase(string titleId, string titleKey, string outputDir)
        {
            var downloader = new WiiUDownloaderLibrary.Downloader(null, null);
            downloader.DownloadAsync(new WiiUDownloaderLibrary.Models.TitleData(titleId, titleKey), outputDir).GetAwaiter().GetResult();
        }
    }

    public sealed class ZipArchiveAdapter : IArchive
    {
        public void ExtractToDirectory(string archivePath, string destinationDir)
        {
            System.IO.Compression.ZipFile.ExtractToDirectory(archivePath, destinationDir);
        }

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
                if (entry.Name.Contains(substring))
                    return entry.Name;
            return null;
        }
    }

    public sealed class JsonConfigStoreAdapter : IJsonConfigStore
    {
        public string ReadAllText(string path) => File.ReadAllText(path);
        public void WriteAllText(string path, string content) => File.WriteAllText(path, content);

        public void SetNestedInt(string jsonPath, string[] segments, int value)
        {
            var root = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(jsonPath));
            Newtonsoft.Json.Linq.JToken node = root;
            foreach (var seg in segments.Take(segments.Length - 1))
                node = node[seg];
            node[segments[segments.Length - 1]] = value;
            File.WriteAllText(jsonPath, root.ToString());
        }
    }

    public sealed class InjectionConfigReaderAdapter : IInjectionConfigReader
    {
        private readonly UWUVCI_AIO_WPF.MainViewModel viewModel;
        public InjectionConfigReaderAdapter(UWUVCI_AIO_WPF.MainViewModel viewModel) { this.viewModel = viewModel; }
        public bool DS_Layout => viewModel.DSLayout;
        public bool ST_Layout => viewModel.STLayout;
        public int Brightness => viewModel.Brightness;
        public int PixelArtUpscaler => viewModel.PixelArtUpscaler;
    }

    public sealed class XmlConfigStoreAdapter : IXmlConfigStore
    {
        public string ReadAllText(string path) => File.ReadAllText(path);
        public void WriteAllText(string path, string content) => File.WriteAllText(path, content);

        public void SetElementText(string xmlPath, string xpath, string value)
        {
            var doc = new System.Xml.XmlDocument();
            doc.Load(xmlPath);
            var node = doc.SelectSingleNode(xpath);
            if (node == null)
                throw new System.IO.InvalidDataException("XPath not found in " + xmlPath + ": " + xpath);
            node.InnerText = value;
            doc.Save(xmlPath);
        }
    }

    public sealed class InteractiveToolRunnerAdapter : IInteractiveToolRunner
    {
        public ToolResult Run(ToolInvocation invocation, System.Collections.Generic.IReadOnlyList<InteractiveStep> steps, int timeoutMs)
        {
            using var process = new System.Diagnostics.Process();
            var si = process.StartInfo;
            si.FileName = invocation.Executable;
            si.Arguments = string.Join(" ", invocation.Arguments);
            si.UseShellExecute = false;
            si.CreateNoWindow = true;
            si.RedirectStandardInput = true;
            si.RedirectStandardOutput = true;
            si.RedirectStandardError = true;
            if (!string.IsNullOrEmpty(invocation.WorkingDirectory))
                si.WorkingDirectory = invocation.WorkingDirectory;

            process.Start();
            process.StandardInput.AutoFlush = true;
            foreach (var step in steps)
            {
                if (step.SettleMs > 0)
                    System.Threading.Thread.Sleep(step.SettleMs);
                process.StandardInput.WriteLine(step.Input);
            }
            process.WaitForExit(timeoutMs);
            return new ToolResult
            {
                ExitCode = process.HasExited ? process.ExitCode : -1,
                StandardOutput = process.StandardOutput.ReadToEnd(),
                StandardError = process.StandardError.ReadToEnd(),
                TimedOut = !process.HasExited
            };
        }
    }

    public sealed class WpfDialogService : IDialogService
    {
        public void ShowError(DialogOptions options) => System.Windows.MessageBox.Show(options.Message, options.Title, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        public void ShowWarning(DialogOptions options) => System.Windows.MessageBox.Show(options.Message, options.Title, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        public bool Confirm(DialogOptions options) => System.Windows.MessageBox.Show(options.Message, options.Title, System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes;
        public DialogResult ShowOpenFileDialog(DialogOptions options)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = options.Title };
            if (dlg.ShowDialog() == true)
                return new DialogResult { Confirmed = true, SelectedPath = dlg.FileName };
            return new DialogResult { Confirmed = false };
        }
        public DialogResult ShowFolderPicker(DialogOptions options)
        {
            using var dlg = new Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog { Title = options.Title, IsFolderPicker = true };
            if (dlg.ShowDialog() == Microsoft.WindowsAPICodePack.Dialogs.CommonFileDialogResult.Ok)
                return new DialogResult { Confirmed = true, SelectedPath = dlg.FileName };
            return new DialogResult { Confirmed = false };
        }
    }
}
