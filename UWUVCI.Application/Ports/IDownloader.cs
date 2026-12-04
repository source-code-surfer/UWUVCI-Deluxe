using System;
using System.IO;
using System.Threading;

namespace UWUVCI.Application.Ports
{
    public interface IDownloader
    {
        string ResolveUrl(string toolId);
        void DownloadFile(string url, string destinationPath, IProgress<double> progress = null);
        void DownloadString(string url, Action<string> onComplete, Action<Exception> onError);
    }
}
