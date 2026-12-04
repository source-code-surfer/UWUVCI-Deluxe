using System;
using UWUVCI.Tools;

internal static class Program
{
    private static int Main(string[] args)
    {
        string manifestPath = args.Length > 0 ? args[0] : "manifest/tool-manifest.json";
        var source = ManifestToolSource.Load(manifestPath);

        Require(source.Resolve("tool-does-not-exist").Found == false, "unknown id accepted");

        foreach (var entry in ReadBlockedIds(manifestPath))
            Require(!source.Resolve(entry).Found, "blocked tool was not rejected: " + entry);

        Console.WriteLine("ManifestToolSource rejection invariants passed.");
        return 0;
    }

    private static string[] ReadBlockedIds(string path)
    {
        var manifest = System.Text.Json.JsonSerializer.Deserialize<ToolManifest>(
            System.IO.File.ReadAllText(path), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var ids = new System.Collections.Generic.List<string>();
        foreach (var t in manifest.tools)
            if (t.blocked) ids.Add(t.id);
        return ids.ToArray();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
