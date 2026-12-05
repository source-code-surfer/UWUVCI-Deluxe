namespace UWUVCI.Application.Ports
{
    public interface IJsonConfigStore
    {
        string ReadAllText(string path);
        void WriteAllText(string path, string content);
        void SetNestedInt(string jsonPath, string[] segments, int value);
    }
}
