using System.Text.Json;

namespace AStoryWealth.Core;

/// <summary>
/// FOMOD choices we ship for mods whose collection saved none (the curator hasn't run the installer for them). Without a choice
/// such a mod is unpacked as a plain archive: its plugins end up in a subfolder MO2 never reads. A choice the collection does
/// carry always wins; these are only a fallback, matched by the file's md5.
/// Shipped embedded; an override at &lt;app&gt;/order/fomod-choices.json wins, like addon-options.json.
/// </summary>
public static class FomodChoices
{
    private const string ResourceName = "fomod-choices.json";
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private sealed class FileShape { public List<Entry> Entries { get; set; } = []; }
    private sealed class Entry { public string Md5 { get; set; } = ""; public string Name { get; set; } = ""; public JsonElement Choices { get; set; } }

    /// <summary>The choices JSON for a file (by md5), or null when we ship none for it.</summary>
    public static string? For(string? md5)
    {
        if (string.IsNullOrWhiteSpace(md5)) return null;
        var hit = Load().FirstOrDefault(e => e.Md5.Equals(md5, StringComparison.OrdinalIgnoreCase));
        return hit is { Choices.ValueKind: JsonValueKind.Object } ? hit.Choices.GetRawText() : null;
    }

    private static List<Entry> Load()
    {
        try
        {
            var local = Path.Combine(AppContext.BaseDirectory, "order", ResourceName);
            if (File.Exists(local)) return JsonSerializer.Deserialize<FileShape>(File.ReadAllText(local), Json)?.Entries ?? [];
            var asm = typeof(FomodChoices).Assembly;
            var res = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(ResourceName, StringComparison.OrdinalIgnoreCase));
            if (res is null) return [];
            using var s = asm.GetManifestResourceStream(res)!;
            return JsonSerializer.Deserialize<FileShape>(s, Json)?.Entries ?? [];
        }
        catch { return []; }
    }
}
