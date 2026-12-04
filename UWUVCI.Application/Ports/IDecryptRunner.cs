namespace UWUVCI.Application.Ports
{
    public interface IDecryptRunner
    {
        void Decrypt(string cKey, string inputPath, string outputPath);
    }
}
