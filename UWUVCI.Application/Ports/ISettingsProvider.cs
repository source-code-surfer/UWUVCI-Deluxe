namespace UWUVCI.Application.Ports
{
    public interface ISettingsProvider
    {
        string OutPath { get; }
        string BasePath { get; }
        string Ckey { get; }
        bool PathsSet { get; }
    }
}
