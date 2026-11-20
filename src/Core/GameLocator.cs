using System.Runtime.Versioning;

namespace AStoryWealth.Core;

/// <summary>What the locator needs from the machine. A seam so tests can run it on fake folders and registry values.</summary>
public interface IGameEnvironment
{
    string? SteamPath();
    /// <summary>A value under HKEY_LOCAL_MACHINE, or null.</summary>
    string? LocalMachineValue(string subKey, string name);
    bool FileExists(string path);
    bool DirectoryExists(string path);
    string[] ReadAllLines(string path);
    string? FileVersion(string path);
}

[SupportedOSPlatform("windows")]
public sealed class WindowsGameEnvironment : IGameEnvironment
{
    public string? SteamPath()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            return key?.GetValue("SteamPath") as string;
        }
        catch { return null; }
    }

    public string? LocalMachineValue(string subKey, string name)
    {
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(subKey);
            return k?.GetValue(name) as string;
        }
        catch { return null; }
    }

    public bool FileExists(string path) => File.Exists(path);
    public bool DirectoryExists(string path) => Directory.Exists(path);
    public string[] ReadAllLines(string path) => File.ReadAllLines(path);
    public string? FileVersion(string path) => GameDowngrader.VersionOf(path);
}

/// <summary>Finds Fallout 4 installs and says which store each came from. Pure lookup: it never writes anything.</summary>
public static class GameLocator
{
    private const string BethesdaKey = @"SOFTWARE\WOW6432Node\Bethesda Softworks\Fallout4";
    private static readonly string GogKey = $@"SOFTWARE\WOW6432Node\GOG.com\Games\{GameStoreInfo.GogProductId}";

    /// <summary>Every Fallout 4 install found, Steam first (the order the installer has always preferred),
    /// each folder once. Empty when none is found.</summary>
    public static List<GameInstall> FindAll(IGameEnvironment env)
    {
        var found = new List<GameInstall>();
        void Add(string? path, GameStore store, string reason)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            path = path.Trim().TrimEnd('\\', '/');
            if (!env.FileExists(Path.Combine(path, "Fallout4.exe"))) return;
            if (found.Any(f => SamePath(f.Path, path))) return;
            found.Add(new GameInstall(path, store, env.FileVersion(Path.Combine(path, "Fallout4.exe")), reason));
        }

        try
        {
            if (env.SteamPath() is { } steam)
            {
                var root = steam.Replace('/', '\\');
                Add(Path.GetFullPath(Path.Combine(root, "steamapps", "common", "Fallout 4")), GameStore.Steam, "Steam library");
                var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (env.FileExists(vdf))
                    foreach (var line in env.ReadAllLines(vdf))
                        if (line.Contains("\"path\"") && line.Contains('"'))
                        {
                            var lib = line.Split('"')[^2].Replace("\\\\", "\\");
                            Add(Path.Combine(lib, "steamapps", "common", "Fallout 4"), GameStore.Steam, "Steam library");
                        }
            }
        }
        catch (Exception ex) { InstallLog.Warn("game", $"steam discovery failed: {ex.Message}"); }

        Add(env.LocalMachineValue(GogKey, "path"), GameStore.Gog, "GOG registry entry");
        Add(env.LocalMachineValue(BethesdaKey, "Installed Path"), GameStore.Bethesda, "Bethesda launcher registry entry");
        return found;
    }

    /// <summary>Works out the store of a folder the user picked (or one an older run recorded). Looks only at
    /// files and the path; an unmarked folder is <see cref="GameStore.Unknown"/>.
    /// The GOG markers (a goggame-&lt;id&gt;.info file, GOG's Galaxy DLL, a GOG folder name) are what GOG's
    /// installer is believed to leave. They are UNVERIFIED against a real GOG install.</summary>
    public static GameInstall Classify(IGameEnvironment env, string path)
    {
        var p = path.TrimEnd('\\', '/');
        var exe = Path.Combine(p, "Fallout4.exe");
        var version = env.FileExists(exe) ? env.FileVersion(exe) : null;

        if (env.FileExists(Path.Combine(p, $"goggame-{GameStoreInfo.GogProductId}.info")))
            return new(p, GameStore.Gog, version, "goggame info file");
        if (env.FileExists(Path.Combine(p, "Galaxy64.dll")) || env.FileExists(Path.Combine(p, "GalaxyPeer64.dll")))
            return new(p, GameStore.Gog, version, "GOG Galaxy DLL");
        if (p.Contains(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase))
            return new(p, GameStore.Steam, version, "inside a steamapps folder");
        if (env.FileExists(Path.Combine(p, "steam_api64.dll")))
            return new(p, GameStore.Steam, version, "steam_api64.dll present");
        if (p.Contains(@"\GOG Games\", StringComparison.OrdinalIgnoreCase) || p.Contains(@"\GOG Galaxy\", StringComparison.OrdinalIgnoreCase))
            return new(p, GameStore.Gog, version, "GOG folder name");
        return new(p, GameStore.Unknown, version, "no store marker");
    }

    /// <summary>The install to use when the person hasn't chosen: the first one found.</summary>
    public static GameInstall? Default(IReadOnlyList<GameInstall> found) => found.Count > 0 ? found[0] : null;

    private static bool SamePath(string a, string b) =>
        string.Equals(a.TrimEnd('\\', '/'), b.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
}
