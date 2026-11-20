namespace AStoryWealth.Core;

/// <summary>Where a Fallout 4 install came from. Steam is the only store the installer has been run against;
/// GOG is the framework for a second one (see docs/game-stores.md). Everything store-specific goes through
/// <see cref="GameStoreInfo"/> so a new store is a table entry, not a hunt through the code.</summary>
public enum GameStore
{
    /// <summary>A folder picked by hand that carries no store marker.</summary>
    Unknown,
    Steam,
    Gog,
    /// <summary>The Bethesda launcher (found through its registry key).</summary>
    Bethesda,
}

/// <summary>A Fallout 4 folder the installer found or was given.</summary>
public sealed record GameInstall(string Path, GameStore Store, string? Version, string Reason)
{
    public string Label => $"{GameStoreInfo.DisplayName(Store)}{(Version is null ? "" : " " + Version)}: {Path}";
}

/// <summary>Per-store facts. Steam's values are exactly what the installer has always used; every other store
/// starts with the same values until a real install of that store shows they differ.</summary>
public static class GameStoreInfo
{
    public static string DisplayName(GameStore s) => s switch
    {
        GameStore.Steam => "Steam",
        GameStore.Gog => "GOG",
        GameStore.Bethesda => "Bethesda launcher",
        _ => "Unknown store",
    };

    /// <summary>The <c>game_edition</c> value written to ModOrganizer.ini. UNVERIFIED for GOG: MO2's Fallout 4
    /// plugin may accept "GOG" here, but that hasn't been checked against a real GOG instance, so every store
    /// keeps "Steam" (today's behaviour). Change the GOG row once it has been tested.</summary>
    public static string Mo2GameEdition(GameStore s) => s switch
    {
        _ => "Steam",
    };

    /// <summary>Root files copied into the Stock Game folder (anything else at the game root is mod residue).
    /// The list is the Steam depot's. A GOG root may hold files that aren't on it; the copy logs every root
    /// .exe/.dll it leaves out so a first GOG run shows what to add here.</summary>
    public static IReadOnlyList<string> RootFiles(GameStore s) => s switch
    {
        _ => SteamRootFiles,
    };

    private static readonly string[] SteamRootFiles =
    [
        "Fallout4.exe", "Fallout4Launcher.exe", "bink2w64.dll", "steam_api64.dll",
        "msvcp110.dll", "msvcr110.dll", "cudart64_75.dll", "nvToolsExt64_1.dll",
        "flexExtRelease_x64.dll", "flexRelease_x64.dll", "GFSDK_GodraysLib.x64.dll",
        "GFSDK_SSAO_D3D11.win64.dll", "Fallout4.ccc", "Fallout4IDs.ccc",
        "Fallout4_Default.ini", "High.ini", "Low.ini", "Medium.ini", "Ultra.ini",
        "nvdebris.txt",
    ];

    /// <summary>The GOG product id for Fallout 4: Game of the Year Edition (also used in the registry key).</summary>
    public const string GogProductId = "1998527297";
}
