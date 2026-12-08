namespace AStoryWealth.Core;

/// <summary>
/// Gives each mod folder the Nexus ids Mod Organizer 2 keeps in its meta.ini, so MO2 knows the mod's Nexus page (links, update checks) and
/// tools such as the curator plugin can tell which Nexus file a mod is. The collection already names the mod id and file id of every mod, so
/// the installer writes them instead of leaving the folder bare.
///
/// The keys are the ones MO2 itself reads and writes (modinforegular.cpp): [General] modid, version, installationFile, repository, gameName
/// (the game's short name) and an [installedFiles] array with modid and fileid. A meta.ini that already has a mod id and a file id (MO2's own,
/// or an earlier run) is left alone; any other settings in an existing file are kept.
/// </summary>
public static class ModMetaWriter
{
    public const string GameShortName = "Fallout4";

    public enum Outcome { Written, AlreadyHadIds, NoFolder, NoNexusIds }

    public static Outcome Write(string modFolder, int modId, long fileId, string version, string? archiveFileName)
    {
        if (!Directory.Exists(modFolder)) return Outcome.NoFolder;
        if (modId <= 0 || fileId <= 0) return Outcome.NoNexusIds;
        var path = Path.Combine(modFolder, "meta.ini");
        var text = File.Exists(path) ? File.ReadAllText(path) : "";
        static string Clean(string? v) => (v ?? "").Trim().Trim('"');
        int.TryParse(Clean(IniEdit.GetValue(text, "General", "modid")), out var haveMod);
        long.TryParse(Clean(IniEdit.GetValue(text, "installedFiles", @"1\fileid")), out var haveFile);
        if (haveMod > 0 && haveFile > 0) return Outcome.AlreadyHadIds;

        string Set(string t, string section, string key, string value) => IniEdit.SetValue(t, section, key, value);
        string KeepOr(string t, string key, string value) => Clean(IniEdit.GetValue(t, "General", key)).Length > 0 ? t : Set(t, "General", key, value);

        text = Set(text, "General", "modid", modId.ToString());
        text = KeepOr(text, "gameName", GameShortName);
        text = KeepOr(text, "repository", "Nexus");
        if (version.Length > 0) text = KeepOr(text, "version", version);
        if (!string.IsNullOrWhiteSpace(archiveFileName)) text = KeepOr(text, "installationFile", Path.GetFileName(archiveFileName));
        text = Set(text, "installedFiles", "size", "1");
        text = Set(text, "installedFiles", @"1\modid", modId.ToString());
        text = Set(text, "installedFiles", @"1\fileid", fileId.ToString());

        var tmp = path + ".tmp";
        File.WriteAllText(tmp, text.EndsWith('\n') ? text : text + "\n", new System.Text.UTF8Encoding(false));
        File.Move(tmp, path, overwrite: true);
        return Outcome.Written;
    }

    /// <summary>The mod's folder in the instance, whichever of its current or older names exists. Null when it isn't installed.</summary>
    public static string? FolderFor(string instanceDir, ModEntry mod)
    {
        foreach (var name in new[] { mod.InstallAs }.Concat(mod.LegacyInstallAs))
        {
            var dir = Path.Combine(instanceDir, "mods", Mo2InstanceWriter.SafeName(name, "installAs"));
            if (Directory.Exists(dir)) return dir;
        }
        return null;
    }

    public sealed record RunResult(int Written, int AlreadyHadIds, int NotInstalled, int NoNexusIds);

    /// <summary>Writes meta.ini for the mods of an install run. <paramref name="archives"/> maps a mod's InstallAs to the archive it came from.</summary>
    public static RunResult WriteFor(string instanceDir, IEnumerable<ModEntry> mods, IReadOnlyDictionary<string, string>? archives = null)
    {
        int written = 0, had = 0, missing = 0, none = 0;
        foreach (var mod in mods)
        {
            if (FolderFor(instanceDir, mod) is not { } dir) { missing++; continue; }
            string? archive = null;
            archives?.TryGetValue(mod.InstallAs, out archive);
            var nx = mod.Nexus;
            switch (Write(dir, nx?.ModId ?? 0, nx?.FileId ?? 0, mod.Version, archive))
            {
                case Outcome.Written: written++; break;
                case Outcome.AlreadyHadIds: had++; break;
                case Outcome.NoNexusIds: none++; break;
                default: missing++; break;
            }
        }
        return new RunResult(written, had, missing, none);
    }

    /// <summary>
    /// For an install made before this existed: works out every mod of the collections the install kept a copy of (.asw\*.collection.json) and
    /// writes the meta.ini the folder lacks. With <paramref name="apply"/> false nothing is written and the result says how many would be.
    /// </summary>
    public static RunResult Backfill(string instanceDir, bool apply)
    {
        int written = 0, had = 0, missing = 0, none = 0;
        var asw = Path.Combine(instanceDir, ".asw");
        var basePath = Path.Combine(asw, OptionalCatalog.BaseAddonId + ".collection.json");
        if (!Directory.Exists(asw)) return new(0, 0, 0, 0);
        var registry = AddonRegistry.Load(instanceDir);
        var baseMods = File.Exists(basePath) ? VortexCollectionMapper.Map(basePath, OptionalCatalog.BaseAddonId).Mods : null;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(asw, "*.collection.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var slug = Path.GetFileName(file)[..^".collection.json".Length];
            AddonManifest manifest;
            try { manifest = VortexCollectionMapper.Map(file, slug); }
            catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or InvalidDataException) { continue; }
            if (slug != OptionalCatalog.BaseAddonId)
            {
                // the same placement the install used, so an add-on mod finds the folder it was given
                AddonPlacement.MarkAnchors(manifest, baseMods, registry, instanceDir);
                AddonPlacement.KeepExistingFolders(manifest, registry, instanceDir);
            }
            foreach (var mod in manifest.Mods)
            {
                if (FolderFor(instanceDir, mod) is not { } dir) { missing++; continue; }
                if (!seen.Add(dir)) continue;                       // a base mod repeated in an add-on
                var nx = mod.Nexus;
                if ((nx?.ModId ?? 0) <= 0 || (nx?.FileId ?? 0) <= 0) { none++; continue; }
                if (!apply)
                {
                    if (HasIds(dir)) had++; else written++;
                    continue;
                }
                switch (Write(dir, nx!.ModId, nx.FileId, mod.Version, null))
                {
                    case Outcome.Written: written++; break;
                    case Outcome.AlreadyHadIds: had++; break;
                    default: none++; break;
                }
            }
        }
        return new RunResult(written, had, missing, none);
    }

    /// <summary>True when the folder's meta.ini says it was installed from this exact Nexus file. The installer then trusts the folder
    /// as it is and doesn't check its hashes, so the person's own edits (and our BA2 patch) survive a normal update run.</summary>
    public static bool InstalledFrom(string dir, int modId, long fileId)
    {
        try
        {
            var path = Path.Combine(dir, "meta.ini");
            if (modId <= 0 || fileId <= 0 || !File.Exists(path)) return false;
            var text = File.ReadAllText(path);
            return int.TryParse((IniEdit.GetValue(text, "General", "modid") ?? "").Trim('"', ' '), out var m) && m == modId
                && long.TryParse((IniEdit.GetValue(text, "installedFiles", @"1\fileid") ?? "").Trim('"', ' '), out var f) && f == fileId;
        }
        catch { return false; }
    }

    private static bool HasIds(string dir)
    {
        var path = Path.Combine(dir, "meta.ini");
        if (!File.Exists(path)) return false;
        var text = File.ReadAllText(path);
        return int.TryParse((IniEdit.GetValue(text, "General", "modid") ?? "").Trim('"', ' '), out var m) && m > 0
            && long.TryParse((IniEdit.GetValue(text, "installedFiles", @"1\fileid") ?? "").Trim('"', ' '), out var f) && f > 0;
    }
}
