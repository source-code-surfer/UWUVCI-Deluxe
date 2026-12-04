namespace UWUVCI.Application.Ports
{
    public interface IPackageRunner
    {
        void Pack(string inputDir, string outputPath, string encryptKey);
    }
}
