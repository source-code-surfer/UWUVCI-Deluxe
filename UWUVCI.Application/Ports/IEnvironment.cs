using System.Collections.Generic;

namespace UWUVCI.Application.Ports
{
    public interface IEnvironment
    {
        bool IsNativeWindows { get; }
        string LocalApplicationDataPath { get; }
        string CurrentDirectory { get; }
        IReadOnlyDictionary<string, string> EnvironmentVariables { get; }
        string ExpandEnvironmentVariables(string path);
    }
}
