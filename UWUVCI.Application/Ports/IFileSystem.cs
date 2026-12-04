using System;
using System.Collections.Generic;
using System.IO;

namespace UWUVCI.Application.Ports
{
    public interface IFileSystem
    {
        bool FileExists(string path);
        bool DirectoryExists(string path);
        void CreateDirectory(string path);
        void DeleteDirectory(string path, bool recursive);
        void DeleteFile(string path);
        Stream OpenRead(string path);
        Stream OpenWrite(string path);
        Stream OpenAppend(string path);
        byte[] ReadAllBytes(string path);
        void WriteAllBytes(string path, byte[] data);
        void Copy(string source, string destination, bool overwrite);
        IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption options);
        IEnumerable<string> EnumerateDirectories(string path);
        string GetCurrentDirectory();
        long GetFileLength(string path);
        long GetAvailableFreeSpace(string path);
    }
}
