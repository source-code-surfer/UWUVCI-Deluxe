namespace UWUVCI.Application.Ports
{
    public interface IDownloadProvider
    {
        void DownloadBase(string titleId, string titleKey, string outputDir);
    }
}
