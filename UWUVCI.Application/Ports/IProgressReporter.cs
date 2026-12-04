using System;

namespace UWUVCI.Application.Ports
{
    public interface IProgressReporter
    {
        void ReportMessage(string message);
        void ReportProgress(int percent);
    }
}
