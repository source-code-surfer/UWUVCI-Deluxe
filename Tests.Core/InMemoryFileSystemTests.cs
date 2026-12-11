using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UWUVCI.Application;
using UWUVCI.Application.Ports;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private sealed class InMemoryFileSystem : IFileSystem
        {
            public Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
            public HashSet<string> Directories = new HashSet<string>();

            private static string Norm(string path) => path.Replace('\\', '/').TrimEnd('/');

            public bool FileExists(string path) => Files.ContainsKey(Norm(path));

            public bool DirectoryExists(string path) => Directories.Contains(Norm(path));

            public void CreateDirectory(string path) => Directories.Add(Norm(path));

            public void DeleteDirectory(string path, bool recursive)
            {
                string p = Norm(path);
                Directories.Remove(p);
                if (recursive)
                {
                    foreach (string f in Files.Keys.Where(k => k.StartsWith(p + "/")).ToList())
                        Files.Remove(f);
                    foreach (string d in Directories.Where(d => d.StartsWith(p + "/")).ToList())
                        Directories.Remove(d);
                }
            }

            public void DeleteFile(string path) => Files.Remove(Norm(path));

            public Stream OpenRead(string path) => new MemoryStream(Files[Norm(path)]);

            public Stream OpenWrite(string path) => new MemoryStream();

            public Stream OpenAppend(string path) => new MemoryStream();

            public byte[] ReadAllBytes(string path) => Files[Norm(path)];

            public void WriteAllBytes(string path, byte[] data) => Files[Norm(path)] = (byte[])data.Clone();

            public void Copy(string source, string destination, bool overwrite)
            {
                string src = Norm(source), dst = Norm(destination);
                if (!overwrite && Files.ContainsKey(dst))
                    throw new IOException("Destination exists.");
                Files[dst] = (byte[])Files[src].Clone();
            }

            public IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption options)
            {
                string p = Norm(path);
                return Files.Keys.Where(k => k.StartsWith(p + "/") &&
                    (options == SearchOption.AllDirectories || !k.Substring(p.Length + 1).Contains('/'))).ToList();
            }

            public IEnumerable<string> EnumerateDirectories(string path)
            {
                string p = Norm(path);
                return Directories.Where(d => d.StartsWith(p + "/") &&
                    !d.Substring(p.Length + 1).Contains('/')).ToList();
            }

            public string GetCurrentDirectory() => "/";

            public long GetFileLength(string path) => Files[Norm(path)].Length;

            public long GetAvailableFreeSpace(string path) => long.MaxValue;
        }

        private static void TestCopyDirectoryThroughFileSystemFake()
        {
            var fs = new InMemoryFileSystem();
            fs.CreateDirectory("src");
            fs.CreateDirectory("src/sub");
            fs.CreateDirectory("src/sub/nested");
            fs.Files["src/a.txt"] = new byte[] { 1, 2, 3 };
            fs.Files["src/sub/b.bin"] = new byte[] { 4, 5 };
            fs.Files["src/sub/nested/c.dat"] = new byte[] { 6 };

            FileSystemOperations.CopyDirectory(fs, "src", "dst", copySubDirs: true);

            Check(fs.Files["dst/a.txt"].SequenceEqual(new byte[] { 1, 2, 3 }), "Top-level file was not copied.");
            Check(fs.Files["dst/sub/b.bin"].SequenceEqual(new byte[] { 4, 5 }), "Nested file was not copied.");
            Check(fs.Files["dst/sub/nested/c.dat"].SequenceEqual(new byte[] { 6 }), "Deeply nested file was not copied.");
            Check(fs.Files.Count == 6, "Copy changed the source tree or dropped files.");

            FileSystemOperations.CopyDirectory(fs, "src", "shallow", copySubDirs: false);
            Check(fs.Files["shallow/a.txt"].SequenceEqual(new byte[] { 1, 2, 3 }), "Shallow copy missed the top-level file.");
            Check(!fs.Files.ContainsKey("shallow/sub/b.bin"), "Shallow copy must not descend into subdirectories.");

            FileSystemOperations.DeleteDirectory(fs, "dst");
            Check(!fs.DirectoryExists("dst") && !fs.Files.Keys.Any(k => k.StartsWith("dst/")),
                "DeleteDirectory did not remove the copied tree.");
            Check(fs.Files["src/a.txt"].SequenceEqual(new byte[] { 1, 2, 3 }), "DeleteDirectory touched the source tree.");
        }
    }
}
