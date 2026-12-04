namespace UWUVCI.Tools
{
    public interface IToolSource
    {
        ToolResolution Resolve(string id);
    }

    public sealed class ToolResolution
    {
        public bool Found { get; set; }
        public ToolManifestEntry Entry { get; set; }
        public string RejectionReason { get; set; }

        public static ToolResolution Ok(ToolManifestEntry entry) => new ToolResolution { Found = true, Entry = entry };
        public static ToolResolution Reject(string reason) => new ToolResolution { Found = false, RejectionReason = reason };
    }
}
