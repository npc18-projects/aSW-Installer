using System.Text.Json;
using AStoryWealth.NexusApi;

namespace AStoryWealth.Core;

/// <summary>
/// Auto-discovers aSW add-ons: the Discord forum lists (published by the sync Action) decides what shows and in which group;
/// the collections themselves come from Nexus (the base collection is left out).
/// A collection's own list of mods is only fetched when someone installs it.
/// </summary>
public static class AddonGrabber
{
    /// <summary>Accounts whose published Fallout 4 collections are the official add-ons.</summary>
    public static readonly string[] OwnerNames =
    [
        "Exoclyps", "Rantanplan76", "AshThaMoth", "aradonsl",
        "lexinight", "ThatGhostBox", "dovakhin1998twitch", "Npc18"
    ];

    private sealed record ApiCache(Dictionary<string, string>? MemberIds = null, DateTime ListedAtUtc = default, List<NexusApiClient.UserCollection>? Listing = null,
        List<NexusApiClient.UserCollection>? Extras = null);

    private static readonly TimeSpan ListingAge = TimeSpan.FromHours(1);
    private static string CacheDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AStoryWealth");
    private static string CachePath => Path.Combine(CacheDir, "nexus-cache.json");
    private static string DiscordPath => Path.Combine(CacheDir, "discord-addons.json");
    public const string DiscordListUrl = "https://raw.githubusercontent.com/npc18-projects/aSW-Installer/addons-data/addons.json";

    private static ApiCache LoadCache()
    {
        try { return File.Exists(CachePath) ? JsonSerializer.Deserialize<ApiCache>(File.ReadAllText(CachePath)) ?? new ApiCache() : new ApiCache(); }
        catch { return new ApiCache(); }
    }

    private static void SaveCache(ApiCache c)
    {
        try { Directory.CreateDirectory(CacheDir); File.WriteAllText(CachePath, JsonSerializer.Serialize(c)); }
        catch { /* a missing cache only costs a request next time */ }
    }

    /// <summary>One entry of the add-on list the Discord sync publishes (addons.json).</summary>
    public sealed record DiscordAddon(string Slug, string Group, bool Community, bool Approved);

    /// <summary>Reads addons.json. Null when it is not a usable list (bad JSON, wrong shape, no entries).</summary>
    public static List<DiscordAddon>? ParseDiscordList(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("addons", out var arr) || arr.ValueKind != JsonValueKind.Array) return null;
            var list = new List<DiscordAddon>();
            foreach (var a in arr.EnumerateArray())
            {
                if (!a.TryGetProperty("slug", out var sl) || sl.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(sl.GetString())) continue;
                a.TryGetProperty("source", out var sr);
                var group = a.TryGetProperty("group", out var g) && g.ValueKind == JsonValueKind.String ? g.GetString() ?? "" : "";
                bool B(string n) => a.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
                list.Add(new DiscordAddon(sl.GetString()!, string.IsNullOrWhiteSpace(group) ? "Other" : group, sr.ValueKind == JsonValueKind.String && sr.GetString() == "community", B("approved")));
            }
            return list.Count > 0 ? list : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>A listed slug the team listing doesn't have: fetched by slug, then given its group and flags.</summary>
    public sealed record ExtraSlug(string Slug, string Group, bool Community, bool NotListed);

    /// <summary>What the Discord list makes of the team listing: collections found in it, slugs to fetch by slug, slugs dropped.</summary>
    public sealed record MergePlan(List<NexusApiClient.UserCollection> Kept, List<ExtraSlug> Extras, List<string> Dropped);

    /// <summary>
    /// Pure merge, no network. Listed = every official entry plus community entries a moderator approved; who owns the collection
    /// doesn't matter (the team listing is only a cheap way to get the data, the rest is fetched by slug). An add-on the user has
    /// installed stays listed even when it would be dropped or is gone from the forums, marked NotListed. The base slug is always
    /// left out. With no list (null) every team collection is kept, ungrouped, plus installed ones the team listing lacks.
    /// </summary>
    public static MergePlan Plan(IReadOnlyList<DiscordAddon>? list, IReadOnlyList<NexusApiClient.UserCollection> team, IEnumerable<string> installed)
    {
        var byTeam = team.Where(c => c.Slug != CollectionSync.BaseSlug).ToDictionary(c => c.Slug, StringComparer.OrdinalIgnoreCase);
        var have = new HashSet<string>(installed.Where(s => s != CollectionSync.BaseSlug), StringComparer.OrdinalIgnoreCase);
        var kept = new List<NexusApiClient.UserCollection>();
        var extras = new List<ExtraSlug>();
        var dropped = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string slug, string? group, bool community, bool notListed)
        {
            seen.Add(slug);
            if (byTeam.TryGetValue(slug, out var c)) kept.Add(c with { Category = group, Community = community, NotListed = notListed });
            else extras.Add(new ExtraSlug(slug, group ?? "", community, notListed));
        }
        if (list is null)
        {
            foreach (var c in byTeam.Values) Add(c.Slug, null, false, false);
            foreach (var s in have.Where(s => !byTeam.ContainsKey(s))) Add(s, null, false, false);
            return new MergePlan(kept, extras, dropped);
        }
        foreach (var d in list)
        {
            if (d.Slug == CollectionSync.BaseSlug || seen.Contains(d.Slug)) continue;
            if (!d.Community || d.Approved) Add(d.Slug, d.Group, d.Community, false);
            else if (have.Contains(d.Slug)) Add(d.Slug, d.Group, true, true);
            else { seen.Add(d.Slug); dropped.Add(d.Slug); }
        }
        foreach (var s in have.Where(s => !seen.Contains(s))) Add(s, "Other", false, true); // post gone from both forums
        return new MergePlan(kept, extras, dropped);
    }

    /// <summary>Puts the group and flags of an extra on the collection fetched for it.</summary>
    public static NexusApiClient.UserCollection Tag(NexusApiClient.UserCollection c, ExtraSlug e) => c with { Category = e.Group, Community = e.Community, NotListed = e.NotListed };

    /// <summary>The Discord list: the saved copy while it is under an hour old, else a fresh download, else the saved copy. Null if there never was one.</summary>
    private static async Task<List<DiscordAddon>?> LoadDiscordListAsync(bool refresh, CancellationToken ct)
    {
        var saved = File.Exists(DiscordPath) ? DiscordPath : null;
        if (saved is not null && !refresh && DateTime.UtcNow - File.GetLastWriteTimeUtc(saved) < ListingAge && ParseDiscordList(File.ReadAllText(saved)) is { } fresh)
            return fresh;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var json = await http.GetStringAsync(DiscordListUrl, ct);
            if (ParseDiscordList(json) is { } list)
            {
                try { Directory.CreateDirectory(CacheDir); File.WriteAllText(DiscordPath, json); } catch { /* the copy is only a fallback */ }
                return list;
            }
            InstallLog.Info("addons", "Discord list downloaded but empty or unreadable.");
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        { InstallLog.Info("addons", $"Discord list: {ex.Message}"); }
        try { return saved is null ? null : ParseDiscordList(File.ReadAllText(saved)); } catch { return null; }
    }

    /// <summary>
    /// Lists the add-ons straight from GraphQL — no archive downloads (base slug excluded).
    /// The Discord forum lists (official, plus approved community posts) decide which collections show and in which group.
    /// Team collections come from one query for all team accounts; other listed ones are fetched by slug (collectionsV2 has no slug filter). With no Discord
    /// list at all it falls back to every team collection. Member ids, the team listing and the extras are kept for an hour
    /// so reopening the app doesn't ask Nexus again. Manifests are only fetched when an add-on installs.
    /// </summary>
    public static async Task<List<NexusApiClient.UserCollection>> ListAsync(NexusCredential apiKey, IProgress<string>? progress = null, CancellationToken ct = default, bool refresh = false)
    {
        void Report(string s) { progress?.Report(s); InstallLog.Info("addons", s); }

        var discord = await LoadDiscordListAsync(refresh, ct);
        var cache = LoadCache();
        using var api = new NexusApiClient(apiKey);

        List<NexusApiClient.UserCollection> team;
        if (!refresh && cache.Listing is { Count: > 0 } && DateTime.UtcNow - cache.ListedAtUtc < ListingAge)
        {
            Report($"{cache.Listing.Count} collections (saved listing).");
            team = cache.Listing;
        }
        else
        {
            var ids = cache.MemberIds ?? new Dictionary<string, string>();
            foreach (var owner in OwnerNames.Where(o => !ids.ContainsKey(o)))
            {
                try { ids[owner] = await api.GetMemberIdAsync(owner, ct); }
                catch (Exception ex) { InstallLog.Info("addons", $"{owner}: {ex.Message}"); } // one bad account must not kill the sweep
            }
            team = ids.Count > 0
                ? await api.ListCollectionsByUsersAsync(OwnerNames.Where(ids.ContainsKey).Select(o => ids[o]), ct: ct)
                : new List<NexusApiClient.UserCollection>();
            Report($"{team.Count} collections from {ids.Count} team accounts.");
            // Keep the member ids whatever happens. Keep the listing only when it is whole: every account found and something
            // came back (a half list saved for an hour would hide add-ons until the next run).
            var whole = team.Count > 0 && OwnerNames.All(ids.ContainsKey);
            cache = new ApiCache(ids, whole ? DateTime.UtcNow : default, whole ? team : null, whole ? null : cache.Extras);
            SaveCache(cache);
        }

        var dir = InstallState.GetInstallDir();
        var installed = dir is null ? [] : AddonRegistry.Load(dir).Addons.Select(x => x.Id).ToList();
        var plan = Plan(discord, team, installed);
        if (discord is null) Report("No Discord add-on list available; showing every team collection.");
        foreach (var s in plan.Dropped) InstallLog.Info("addons", $"{s}: community add-on without the approval tag, not listed.");
        var slugs = plan.Extras.Select(e => e.Slug).ToList();
        var extras = (cache.Extras ?? []).Where(e => slugs.Contains(e.Slug, StringComparer.OrdinalIgnoreCase)).ToList();
        var missing = slugs.Where(s => !extras.Any(e => string.Equals(e.Slug, s, StringComparison.OrdinalIgnoreCase))).ToList();
        foreach (var slug in missing)
        {
            try { extras.Add(await api.GetUserCollectionAsync(slug, ct: ct)); }
            catch (Exception ex) when (!ct.IsCancellationRequested) { InstallLog.Info("addons", $"{slug}: {ex.Message}"); } // gone or private: skip it
        }
        if (missing.Count > 0) SaveCache(cache with { Extras = extras });
        var result = plan.Kept.ToList();
        foreach (var e in extras)
            if (plan.Extras.FirstOrDefault(x => string.Equals(x.Slug, e.Slug, StringComparison.OrdinalIgnoreCase)) is { } x) result.Add(Tag(e, x));
        Report($"{result.Count} add-ons ({plan.Kept.Count} from the team listing, {result.Count - plan.Kept.Count} fetched by slug).");
        return result;
    }
}
