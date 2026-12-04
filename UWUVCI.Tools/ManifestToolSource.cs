using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace UWUVCI.Tools
{
    public sealed class ManifestToolSource : IToolSource
    {
        private readonly Dictionary<string, ToolManifestEntry> byId;

        private ManifestToolSource(Dictionary<string, ToolManifestEntry> byId)
        {
            this.byId = byId;
        }

        public static ManifestToolSource Load(string path)
        {
            string json = File.ReadAllText(path);
            var manifest = JsonSerializer.Deserialize<ToolManifest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (manifest == null || manifest.manifest_version != 1)
                throw new InvalidDataException("Unsupported tool manifest version.");

            var map = new Dictionary<string, ToolManifestEntry>(StringComparer.Ordinal);
            foreach (var entry in manifest.tools)
                map[entry.id] = entry;
            return new ManifestToolSource(map);
        }

        public ToolResolution Resolve(string id)
        {
            if (!byId.TryGetValue(id, out var entry))
                return ToolResolution.Reject($"tool '{id}' is not listed in the pinned manifest");

            if (entry.blocked)
                return ToolResolution.Reject($"tool '{id}' is blocked: {entry.blocked_reason}");

            if (string.IsNullOrWhiteSpace(entry.immutable_url))
                return ToolResolution.Reject($"tool '{id}' has no immutable_url");

            if (string.IsNullOrWhiteSpace(entry.sha256))
                return ToolResolution.Reject($"tool '{id}' has no sha256 digest");

            return ToolResolution.Ok(entry);
        }
    }
}
