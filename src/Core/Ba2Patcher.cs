namespace AStoryWealth.Core;

/// <summary>
/// Changes the version number in the header of Fallout 4 BA2 archives from 1 to 8. The game reads both; version 8 is known to
/// load a little faster and to avoid the endless loading screen that large numbers of BA2s can cause. Only that one number
/// changes, and every file changed is written down so it can be put back.
/// </summary>
public static class Ba2Patcher
{
    public const int OldVersion = 1, NewVersion = 8;
    private static readonly byte[] Magic = "BTDX"u8.ToArray();

    /// <summary>Where the list of patched files is kept, one path per line relative to the install folder.</summary>
    public static string RecordPath(string instanceDir) => Path.Combine(instanceDir, ".asw", "ba2-patched.txt");

    /// <summary>
    /// Whether this install's game can read version 8 archives: the Next-Gen exe (1.10.980 and later) can; the older exe the
    /// collection downgrades to (1.10.163) only with the Backported BA2 Support F4SE plugin. Without one of them, patched
    /// archives would not load, so nothing is patched.
    /// </summary>
    public static (bool Ok, string Detail) GameCanReadV8(string instanceDir)
    {
        var game = Path.Combine(instanceDir, "Stock Game");
        var exe = Path.Combine(game, "Fallout4.exe");
        if (!File.Exists(exe)) return (false, "Fallout4.exe wasn't found in the install's Stock Game folder.");
        var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
        var ver = new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart, v.FilePrivatePart);
        if (ver >= new Version(1, 10, 980, 0)) return (true, $"Fallout4.exe {ver} is the Next-Gen version.");
        var enabled = InstallHealth.ReadMods(instanceDir).Where(m => m.Enabled).Select(m => Path.Combine(instanceDir, "mods", m.Name, "F4SE", "Plugins"));
        var folders = enabled.Append(Path.Combine(game, "Data", "F4SE", "Plugins"));
        var plugin = folders.Where(Directory.Exists).SelectMany(d => Directory.EnumerateFiles(d, "*BA2Support*.dll")).FirstOrDefault();
        return plugin is not null ? (true, $"Fallout4.exe {ver} is the older version, with {Path.GetFileName(plugin)} installed.")
            : (false, $"Fallout4.exe {ver} is the older version and the Backported BA2 Support plugin isn't installed, so version 8 archives wouldn't load.");
    }

    /// <summary>The header's version, or null when the file isn't a BA2 of a kind the game uses (GNRL or DX10) or can't be read.</summary>
    public static int? ReadVersion(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var head = new byte[12];
            if (fs.Read(head, 0, 12) != 12 || !head.AsSpan(0, 4).SequenceEqual(Magic)) return null;
            var type = System.Text.Encoding.ASCII.GetString(head, 8, 4);
            if (type != "GNRL" && type != "DX10") return null;
            return BitConverter.ToInt32(head, 4);
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>Every BA2 in the mods folder that is still version 1.</summary>
    public static List<string> Scan(string instanceDir, CancellationToken ct = default)
    {
        var mods = Path.Combine(instanceDir, "mods");
        var found = new List<string>();
        if (!Directory.Exists(mods)) return found;
        foreach (var f in Directory.EnumerateFiles(mods, "*.ba2", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            if (ReadVersion(f) == OldVersion) found.Add(f);
        }
        return found;
    }

    /// <summary>Patches the given files, returning how many were changed and the ones that couldn't be (locked, read-only).</summary>
    public static (int Patched, List<string> Failed) Patch(string instanceDir, IEnumerable<string> files, CancellationToken ct = default)
    {
        var (ok, why) = GameCanReadV8(instanceDir);
        if (!ok) throw new InvalidOperationException(why);
        var done = new List<string>();
        var failed = new List<string>();
        foreach (var f in files)
        {
            ct.ThrowIfCancellationRequested();
            if (SetVersion(f, OldVersion, NewVersion)) done.Add(f); else failed.Add(f);
        }
        if (done.Count > 0)
        {
            var rec = RecordPath(instanceDir);
            Directory.CreateDirectory(Path.GetDirectoryName(rec)!);
            File.AppendAllLines(rec, done.Select(d => Path.GetRelativePath(instanceDir, d)));
        }
        if (done.Count + failed.Count > 0)
            InstallLog.Info("ba2", $"patched {done.Count} BA2 archive(s) from version {OldVersion} to {NewVersion}" + (failed.Count > 0 ? $", {failed.Count} couldn't be changed" : ""));
        return (done.Count, failed);
    }

    /// <summary>Puts back version 1 on every file this patcher changed. Files that are gone or no longer version 8 are left alone.</summary>
    public static int Undo(string instanceDir, CancellationToken ct = default)
    {
        var rec = RecordPath(instanceDir);
        if (!File.Exists(rec)) return 0;
        var n = 0;
        var stillPatched = new List<string>();
        foreach (var rel in File.ReadAllLines(rec).Where(l => l.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            var full = Path.GetFullPath(Path.Combine(instanceDir, rel));
            if (!Mo2InstanceWriter.IsInsideFolder(instanceDir, full) || !File.Exists(full)) continue;
            if (ReadVersion(full) != NewVersion) continue;
            if (SetVersion(full, NewVersion, OldVersion)) n++; else stillPatched.Add(rel);
        }
        if (stillPatched.Count == 0) File.Delete(rec); else File.WriteAllLines(rec, stillPatched);
        InstallLog.Info("ba2", $"restored {n} BA2 archive(s) to version {OldVersion}");
        return n;
    }

    /// <summary>Writes the new version number, but only into a BA2 that has the expected one. Checked again after writing.</summary>
    private static bool SetVersion(string path, int from, int to)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            var head = new byte[12];
            if (fs.Read(head, 0, 12) != 12 || !head.AsSpan(0, 4).SequenceEqual(Magic) || BitConverter.ToInt32(head, 4) != from) return false;
            var type = System.Text.Encoding.ASCII.GetString(head, 8, 4);
            if (type != "GNRL" && type != "DX10") return false;
            fs.Position = 4;
            fs.Write(BitConverter.GetBytes(to), 0, 4);
            fs.Flush(true);
            fs.Position = 4;
            var check = new byte[4];
            return fs.Read(check, 0, 4) == 4 && BitConverter.ToInt32(check, 0) == to;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}
