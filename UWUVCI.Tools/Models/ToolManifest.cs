using System;
using System.Collections.Generic;

namespace UWUVCI.Tools
{
    public sealed class ToolManifest
    {
        public int manifest_version { get; set; }
        public DateTime generated_at { get; set; }
        public List<ToolManifestEntry> tools { get; set; } = new List<ToolManifestEntry>();
    }

    public sealed class ToolManifestEntry
    {
        public string id { get; set; }
        public string exact_version { get; set; }
        public List<string> platforms { get; set; } = new List<string>();
        public List<string> architecture { get; set; } = new List<string>();
        public string canonical_upstream { get; set; }
        public string immutable_url { get; set; }
        public string sha256 { get; set; }
        public string license { get; set; }
        public string license_evidence_url { get; set; }
        public string signature { get; set; }
        public List<string> archive_members { get; set; } = new List<string>();
        public int? invocation_contract_version { get; set; }
        public bool blocked { get; set; }
        public string blocked_reason { get; set; }
    }
}
