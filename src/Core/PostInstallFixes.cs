using System.Text.Json;
using System.Text.Json.Serialization;

namespace AStoryWealth.Core;

/// <summary>
/// One fix from the list shipped inside the exe (Data/fixes.json). A fix is data, never a program: it changes one INI value,
/// switches one plugin on, or moves one file inside the install out of the way. The list is covered by the exe's signature,
/// and a collection can't add to it.
/// </summary>
public sealed class FixEntry
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("detail")] public string Detail { get; set; } = "";
    /// <summary>"ini-set", "enable-plugin" or "move-file".</summary>
    [JsonPropertyName("action")] public string Action { get; set; } = "";
    /// <summary>ini-set: the profile INI's file name (fallout4.ini). move-file: the path inside the install folder. enable-plugin: the plugin's file name.</summary>
    [JsonPropertyName("target")] public string Target { get; set; } = "";
    [JsonPropertyName("section")] public string? Section { get; set; }
    [JsonPropertyName("key")] public string? Key { get; set; }
    [JsonPropertyName("value")] public string? Value { get; set; }
}

public static class PostInstallFixes
{
    public const string BackupSuffix = ".asw-backup";

    public static List<FixEntry> Load()
    {
        var asm = typeof(PostInstallFixes).Assembly;
        var res = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(".fixes.json", StringComparison.OrdinalIgnoreCase));
        if (res is null) return [];
        using var s = asm.GetManifestResourceStream(res)!;
        return Parse(new StreamReader(s).ReadToEnd());
    }

    public static List<FixEntry> Parse(string json)
    {
        try { return JsonSerializer.Deserialize<List<FixEntry>>(json) ?? []; }
        catch (JsonException) { return []; }
    }

    private static string? PathFor(string instanceDir, FixEntry f) => f.Action switch
    {
        "ini-set" when f.Target.Length > 0 && f.Target.IndexOfAny(['/', '\\']) < 0 => Path.Combine(InstallHealth.ProfileDir(instanceDir), f.Target),
        "enable-plugin" => Path.Combine(InstallHealth.ProfileDir(instanceDir), "plugins.txt"),
        "move-file" => Safe(instanceDir, f.Target),
        _ => null,
    };

    private static string? Safe(string instanceDir, string rel)
    {
        if (string.IsNullOrWhiteSpace(rel) || Path.IsPathRooted(rel)) return null;
        var full = Path.GetFullPath(Path.Combine(instanceDir, rel));
        return Mo2InstanceWriter.IsInsideFolder(instanceDir, full) && !full.Equals(Path.GetFullPath(instanceDir), StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    /// <summary>True when this install still has the problem the fix is for.</summary>
    public static bool Needed(string instanceDir, FixEntry f)
    {
        var path = PathFor(instanceDir, f);
        if (path is null || !File.Exists(path)) return false;
        switch (f.Action)
        {
            case "ini-set":
                return f.Section is not null && f.Key is not null && f.Value is not null
                    && !string.Equals(IniEdit.GetValue(File.ReadAllText(path), f.Section, f.Key), f.Value, StringComparison.OrdinalIgnoreCase);
            case "enable-plugin":
                return InstallHealth.ReadPlugins(instanceDir).Any(p => !p.Enabled && p.Name.Equals(f.Target, StringComparison.OrdinalIgnoreCase));
            case "move-file":
                return true;
            default:
                return false;
        }
    }

    /// <summary>Applies one fix. The old file is kept next to the new one as .asw-backup.</summary>
    public static void Apply(string instanceDir, FixEntry f)
    {
        var path = PathFor(instanceDir, f) ?? throw new InvalidOperationException($"Fix \"{f.Id}\" is not valid for this install.");
        if (!File.Exists(path)) throw new FileNotFoundException("Nothing to fix here.", path);
        switch (f.Action)
        {
            case "ini-set":
                if (f.Section is null || f.Key is null || f.Value is null) throw new InvalidOperationException($"Fix \"{f.Id}\" is incomplete.");
                Backup(path);
                File.WriteAllText(path, IniEdit.SetValue(File.ReadAllText(path), f.Section, f.Key, f.Value));
                break;
            case "enable-plugin":
                Backup(path);
                var lines = File.ReadAllLines(path).Select(l =>
                    l.Trim() is { Length: > 0 } t && t[0] != '#' && t[0] is not ('*' or '+') && t.Equals(f.Target, StringComparison.OrdinalIgnoreCase) ? "*" + t : l).ToArray();
                File.WriteAllLines(path, lines);
                break;
            case "move-file":
                var dest = path + BackupSuffix;
                if (File.Exists(dest)) dest = path + "." + DateTime.Now.ToString("yyyyMMddHHmmss") + BackupSuffix;
                File.Move(path, dest);
                break;
        }
        InstallLog.Info("fix", $"applied \"{f.Title}\" ({f.Action} {f.Target})");
    }

    private static void Backup(string path)
    {
        var bak = path + BackupSuffix;
        if (!File.Exists(bak)) File.Copy(path, bak);
    }
}
