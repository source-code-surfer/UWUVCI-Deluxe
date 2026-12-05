using System.Collections.Generic;

namespace UWUVCI.Application.Ports
{
    public interface IArchive
    {
        void ExtractToDirectory(string archivePath, string destinationDir);
        void CreateFromFile(string archivePath, string sourceFile, string entryName);
        string FirstEntryContaining(string archivePath, string substring);
    }
}
