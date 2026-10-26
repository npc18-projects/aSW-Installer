namespace AStoryWealth.Core;

/// <summary>Which mods replace files of which others. Informational: a curated list has thousands of overlaps by design.</summary>
public sealed record ConflictReport(int EnabledMods, int ConflictingFiles, List<ConflictReport.Pair> Pairs)
{
    /// <summary>The mod that wins and the mod that loses, with how many files they share.</summary>
    public sealed record Pair(string Winner, string Loser, int Files);
}

public static class ConflictScan
{
    private static readonly HashSet<string> Ignored = new(StringComparer.OrdinalIgnoreCase)
        { ".txt", ".md", ".pdf", ".jpg", ".jpeg", ".png", ".url", ".rtf", ".docx", ".html" };

    /// <summary>
    /// Walks the enabled mods from lowest to highest priority. A file path seen again is a conflict: the later (higher priority)
    /// mod wins. Slow for a big list, so call it off the UI thread.
    /// </summary>
    public static ConflictReport Run(string instanceDir, int top = 25, CancellationToken ct = default)
    {
        var modsDir = Path.Combine(instanceDir, "mods");
        var enabled = InstallHealth.ReadMods(instanceDir).Where(m => m.Enabled).Select(m => m.Name).Reverse().ToList();   // lowest priority first
        var owner = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var pairs = new Dictionary<(string, string), int>();
        var files = 0;
        foreach (var mod in enabled)
        {
            ct.ThrowIfCancellationRequested();
            var root = Path.Combine(modsDir, mod);
            if (!Directory.Exists(root)) continue;
            foreach (var full in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(root, full);
                if (rel.Equals("meta.ini", StringComparison.OrdinalIgnoreCase) || Ignored.Contains(Path.GetExtension(rel))) continue;
                if (owner.TryGetValue(rel, out var previous) && !previous.Equals(mod, StringComparison.OrdinalIgnoreCase))
                {
                    files++;
                    pairs[(mod, previous)] = pairs.GetValueOrDefault((mod, previous)) + 1;
                }
                owner[rel] = mod;
            }
        }
        return new ConflictReport(enabled.Count, files,
            pairs.OrderByDescending(p => p.Value).Take(top).Select(p => new ConflictReport.Pair(p.Key.Item1, p.Key.Item2, p.Value)).ToList());
    }
}
