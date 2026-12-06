namespace UWUVCI.Application.Ports
{
    // Read/write XML config files (meta.xml); mirrors IJsonConfigStore for the
    // Wii/GameCube meta.xml edits that use XPath-based element updates.
    public interface IXmlConfigStore
    {
        string ReadAllText(string path);
        void WriteAllText(string path, string content);
        void SetElementText(string xmlPath, string xpath, string value);
    }
}
