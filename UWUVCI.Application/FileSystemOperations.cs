using System;
using System.IO;

namespace UWUVCI.Application
{
    public static class FileSystemOperations
    {
        public static void DeleteDirectory(Ports.IFileSystem fs, string path)
        {
            if (fs.DirectoryExists(path))
                fs.DeleteDirectory(path, true);
        }

        public static void CopyDirectory(Ports.IFileSystem fs, string sourceDir, string destDir, bool copySubDirs)
        {
            if (!fs.DirectoryExists(sourceDir))
                throw new DirectoryNotFoundException($"Source directory does not exist or could not be found: {sourceDir}");

            if (!fs.DirectoryExists(destDir))
                fs.CreateDirectory(destDir);

            foreach (string file in fs.EnumerateFiles(sourceDir, "*", SearchOption.TopDirectoryOnly))
            {
                string name = Path.GetFileName(file);
                fs.Copy(file, Path.Combine(destDir, name), true);
            }

            if (copySubDirs)
            {
                foreach (string subdir in fs.EnumerateDirectories(sourceDir))
                {
                    string name = new DirectoryInfo(subdir).Name;
                    CopyDirectory(fs, subdir, Path.Combine(destDir, name), true);
                }
            }
        }
    }
}
