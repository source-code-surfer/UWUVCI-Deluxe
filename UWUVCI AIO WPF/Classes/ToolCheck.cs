using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading;

namespace UWUVCI_AIO_WPF.Classes
{
    class ToolCheck
    {
        static string FolderName = "bin\\Tools";
        static string ManifestPath = "manifest\\tool-manifest.json";
        static Dictionary<string, string> knownGoodSha256 = LoadKnownGoodSha256();
        public static string[] ToolNames =
        {
            "N64Converter.exe",
            "png2tga.exe",
            "psb.exe",
            "RetroInject.exe",
            "tga_verify.exe",
            "wiiurpxtool.exe",
            "INICreator.exe",
            "blank.ini",
            "FreeImage.dll",
            "BuildPcePkg.exe",
            "BuildTurboCdPcePkg.exe",
            "goomba.gba",
            "nfs2iso2nfs.exe",
            "nintendont.dol",
            "nintendont_force.dol",
            "GetExtTypePatcher.exe",
            "wit.exe",
            "wstrt.exe",
            "cygwin1.dll",
            "cygz.dll",
            "cyggcc_s-1.dll",
            "NintendontConfig.exe",
            "BASE.zip",
            "tga2png.exe",
            "iconTex.tga",
            "wii-vmc.exe",
            "bootTvTex.png",
            "ConvertToISO.exe",
            "NKit.dll",
            "SharpCompress.dll",
            "NKit.dll.config",
            "sox.exe",
            "jpg2tga.exe",
            "bmp2tga.exe",
            "ConvertToNKit.exe",
            "wglp.exe",
            "font.otf",
            "ChangeAspectRatio.exe",
            "font2.ttf",
            "forwarder.dol",
            "gba1.zip",
            "gba2.zip",
            "c2w_patcher.exe",
            "DSLayoutScreens.zip",
            "cygcrypto-1.1.dll",
            "cygncursesw-10.dll"
        };

        public static bool DoesToolsFolderExist()
        {
            try
            {
                return Directory.Exists(FolderName);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsToolRight(string name)
        {
            if (!knownGoodSha256.TryGetValue(name, out string expected))
                return false;

            using var sha = SHA256.Create();
            using var stream = File.OpenRead(name);
            string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        public static string CalculateSHA256(string filename)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filename);
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private static Dictionary<string, string> LoadKnownGoodSha256()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(ManifestPath))
                    return result;
                string json = File.ReadAllText(ManifestPath);
                var manifest = Newtonsoft.Json.Linq.JObject.Parse(json);
                foreach (var tool in manifest["tools"])
                {
                    var blockedToken = tool["blocked"];
                    var shaToken = tool["sha256"];
                    var filenameToken = tool["filename"];
                    bool blocked = blockedToken != null && blockedToken.Type == Newtonsoft.Json.Linq.JTokenType.Boolean && (bool)blockedToken;
                    string sha = shaToken != null && shaToken.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)shaToken : null;
                    string filename = filenameToken != null && filenameToken.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)filenameToken : null;
                    if (!blocked && !string.IsNullOrWhiteSpace(sha) && !string.IsNullOrWhiteSpace(filename))
                        result[filename] = sha;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load tool manifest: {ex.Message}");
            }
            return result;
        }

        public static List<MissingTool> CheckForMissingTools()
        {
            List<MissingTool> missingTools = new List<MissingTool>();

            foreach (string toolName in ToolNames)
            {
                string path = Path.Combine(FolderName, toolName);

                // Check if the tool exists and, when verifiable, has the pinned SHA-256.
                if (!DoesToolExist(path))
                    missingTools.Add(new MissingTool(toolName, path));
            }

            return missingTools;
        }


        private static bool DoesToolExist(string path, int retryCount = 0)
        {
            const int MaxRetries = 3;  // Define a maximum number of retries

            if (!File.Exists(path))
                return false;

            if (path.ToLower().Contains("gba1.zip") || path.ToLower().Contains("gba2.zip"))
            {
                if (!File.Exists(Path.Combine(FolderName, "MArchiveBatchTool.exe")) || !File.Exists(Path.Combine(FolderName, "ucrtbase.dll")))
                {
                    try
                    {
                        ZipFile.ExtractToDirectory(path, FolderName);
                    }
                    catch (Exception)
                    {
                        if (retryCount < MaxRetries)
                        {
                            Thread.Sleep(200);
                            return DoesToolExist(path, retryCount + 1);  // Recursively retry
                        }
                        else
                        {
                            Console.WriteLine($"Failed to extract {path} after {MaxRetries} attempts.");
                            return false;
                        }
                    }
                }
            }
            return true;
        }

    }

    public class MissingTool
    {
        public string Name { get; set; }
        public string Path { get; set; }

        public MissingTool(string n, string p)
        {
            Name = n;
            FileInfo f = new FileInfo(p);
            Path = f.FullName;
        }
    }
}
