namespace AStoryWealth.Installer;

// Collection endorse, "did this revision work?" votes and the mod lists of installed add-ons.
// Every call to Nexus here comes from a button the user pressed, never in bulk.
public partial class MainWindow
{
    private long? _myUserId;                       // the signed-in Nexus user id (same number as a member id)
    private static readonly object _voteLock = new();
    private readonly Dictionary<string, NexusApiClient.CollectionIds?> _collIds = new();
    private readonly Dictionary<string, Dictionary<int, long>> _uploaders = new();
    private readonly HashSet<string> _endorsedColl = new(StringComparer.OrdinalIgnoreCase);

    private sealed record CollCtl(Panel Root, Button Endorse, TextBlock Line, Panel Row, Button Yes, Button No, TextBlock Status);

    private CollCtl Ctl(string which) => which == "base"
        ? new(PnlBaseVote, BtnBaseEndorse, TxtBaseVote, PnlBaseVoteRow, BtnBaseVoteYes, BtnBaseVoteNo, TxtBaseVoteStatus)
        : new(PnlAddVote, BtnAddEndorse, TxtAddVote, PnlAddVoteRow, BtnAddVoteYes, BtnAddVoteNo, TxtAddVoteStatus);

    private string? SlugFor(string which) => which == "base" ? CollectionSync.BaseSlug : _addonDetailCard?.Slug;

    /// <summary>"…/collections/slug/r12/collection.json" -> 12; 0 when the file isn't in a revision folder.</summary>
    private static int RevisionFromJsonPath(string? path)
    {
        var dir = Path.GetFileName(Path.GetDirectoryName(path ?? ""));
        return dir is { Length: > 1 } && dir[0] == 'r' && int.TryParse(dir[1..], out var n) ? n : 0;
    }

    /// <summary>The revision of a collection this instance has installed, or null.</summary>
    private int? InstalledRevision(string slug)
    {
        var dir = InstallState.GetInstallDir();
        if (dir is null) return null;
        if (slug == CollectionSync.BaseSlug)
            return new CollectionSync(SyncCacheDir).LoadState() is { } st && st.Revision > 0 ? st.Revision : null;
        var rev = AddonRegistry.Load(dir).Addons.FirstOrDefault(a => a.Id.Equals(slug, StringComparison.OrdinalIgnoreCase))?.Revision;
        return rev is { Length: > 0 } && int.TryParse(rev.TrimStart('r'), out var n) ? n : null;
    }

    private async Task<NexusApiClient.CollectionIds?> CollectionIdsAsync(string slug, int revision)
    {
        var key = $"{slug}|{revision}";
        if (_collIds.TryGetValue(key, out var have)) return have;
        if (_cred is null) return null;
        try
        {
            using var api = new NexusApiClient(_cred);
            var ids = await api.GetCollectionIdsAsync(slug, revision);
            return _collIds[key] = ids;
        }
        catch (Exception ex)
        {
            InstallLog.Info("votes", $"collection ids for {slug}: {ex.Message.Split('\n')[0]}");
            return null;   // not cached: tried again next time
        }
    }

    private static string Short(string s) => s.Length > 120 ? s[..120] + "…" : s;

    /// <summary>Fills the endorse button and the vote row of a collection page ("base" or "addon").</summary>
    private async void RefreshCollectionActions(string which)
    {
        if (SlugFor(which) is not { } slug) return;
        var c = Ctl(which);
        var installed = InstalledRevision(slug);
        c.Root.IsVisible = true;
        c.Line.IsVisible = c.Row.IsVisible = c.Status.IsVisible = false;
        c.Endorse.IsVisible = true;
        c.Endorse.Content = "Endorse this collection";
        if (!_signedIn || _cred is null)
        {
            c.Endorse.IsEnabled = false;
            ToolTip.SetTip(c.Endorse, "Sign in to Nexus first");
            return;
        }
        ToolTip.SetTip(c.Endorse, null);
        c.Endorse.IsEnabled = false;
        var ids = await CollectionIdsAsync(slug, installed ?? 0);
        if (SlugFor(which) != slug) return;   // the page moved on
        var buttons = VoteStore.ButtonsFor(true, ids?.AuthorMemberId, _myUserId);
        if (buttons != VoteStore.CollectionButtons.Ready)
        {
            c.Endorse.IsVisible = false;
            if (VoteStore.IsAuthor(ids?.AuthorMemberId, _myUserId)) { c.Line.Text = "This is your collection."; c.Line.IsVisible = true; }
            return;
        }
        var endorsed = _endorsedColl.Contains(slug);
        c.Endorse.IsEnabled = !endorsed;
        if (endorsed) c.Endorse.Content = "Endorsed";
        var rec = VoteStore.Find(VoteStore.Load(), slug, installed ?? -1);
        var state = VoteStore.Decide(rec, DateTime.UtcNow, installed, false, true);
        switch (state.Kind)
        {
            case VoteStore.VoteKind.Waiting:
                c.Line.Text = $"You can rate this revision from {state.Until!.Value.ToLocalTime():g}.";
                c.Line.IsVisible = true;
                break;
            case VoteStore.VoteKind.Ask:
                c.Row.IsVisible = true;
                c.Yes.IsEnabled = c.No.IsEnabled = true;
                break;
            case VoteStore.VoteKind.Voted:
                c.Line.Text = state.Rating == "positive" ? "Thanks — you said it worked." : "Thanks — you said it didn't work.";
                c.Line.IsVisible = true;
                break;
        }
    }

    private async void OnCollEndorse(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string which } btn || SlugFor(which) is not { } slug || _cred is null) return;
        var c = Ctl(which);
        btn.IsEnabled = false;
        c.Status.IsVisible = false;
        try
        {
            var ids = await CollectionIdsAsync(slug, InstalledRevision(slug) ?? 0);
            if (ids is null || VoteStore.IsAuthor(ids.AuthorMemberId, _myUserId)) { c.Status.Text = "Couldn't check this collection. Try again."; c.Status.IsVisible = true; btn.IsEnabled = true; return; }
            using var api = new NexusApiClient(_cred);
            var (ok, msg) = await api.EndorseCollectionAsync(ids.CollectionId);
            InstallLog.Info("votes", $"endorse collection {slug}: {(ok ? "ok" : msg)}");
            if (ok) { _endorsedColl.Add(slug); btn.Content = "Endorsed"; }
            else { c.Status.Text = Short(msg); c.Status.IsVisible = true; btn.IsEnabled = true; }
        }
        catch (NexusSignedOutException) { c.Status.Text = "Sign in to Nexus first."; c.Status.IsVisible = true; btn.IsEnabled = true; }
        catch (Exception ex)
        {
            InstallLog.Warn("votes", $"endorse collection {slug}: {ex.Message}");
            c.Status.Text = Short(ex.Message.Split('\n')[0]); c.Status.IsVisible = true; btn.IsEnabled = true;
        }
    }

    private async void OnCollVote(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || tag.Split(':') is not [var which, var dir] || SlugFor(which) is not { } slug || _cred is null) return;
        var c = Ctl(which);
        var positive = dir == "up";
        c.Yes.IsEnabled = c.No.IsEnabled = false;
        c.Status.IsVisible = false;
        try
        {
            var installed = InstalledRevision(slug);
            if (installed is not int rev) return;
            var rec = VoteStore.Find(VoteStore.Load(), slug, rev);
            var ids = await CollectionIdsAsync(slug, rev);
            // the same rules as the row: ask only when it is due, and never for the author
            if (VoteStore.Decide(rec, DateTime.UtcNow, rev, VoteStore.IsAuthor(ids?.AuthorMemberId, _myUserId), true).Kind != VoteStore.VoteKind.Ask || ids is null)
            { RefreshCollectionActions(which); return; }
            using var api = new NexusApiClient(_cred);
            var (ok, msg) = await api.RateRevisionAsync(rec!.RevisionId > 0 ? rec.RevisionId : ids.RevisionId, positive);
            InstallLog.Info("votes", $"rate {slug} r{rev} {(positive ? "positive" : "negative")}: {(ok ? "ok" : msg)}");
            if (ok)
            {
                lock (_voteLock)
                {
                    var file = VoteStore.Load();
                    if (VoteStore.Find(file, slug, rev) is { } r) { r.Voted = true; r.Rating = positive ? "positive" : "negative"; r.RevisionId = ids.RevisionId; VoteStore.Save(file); }
                }
                RefreshCollectionActions(which);
            }
            else { c.Status.Text = Short(msg); c.Status.IsVisible = true; c.Yes.IsEnabled = c.No.IsEnabled = true; }
        }
        catch (NexusSignedOutException) { c.Status.Text = "Sign in to Nexus first."; c.Status.IsVisible = true; c.Yes.IsEnabled = c.No.IsEnabled = true; }
        catch (Exception ex)
        {
            InstallLog.Warn("votes", $"rate {slug}: {ex.Message}");
            c.Status.Text = Short(ex.Message.Split('\n')[0]); c.Status.IsVisible = true; c.Yes.IsEnabled = c.No.IsEnabled = true;
        }
    }

    /// <summary>
    /// Notes that an install of a base or add-on revision started (Vortex does the same), unless the signed-in user wrote the
    /// collection. A revision that already has a record keeps it, so a reinstall or an optional-content job doesn't restart the clock.
    /// </summary>
    private async Task RecordVoteStartAsync(string installId, string jsonPath)
    {
        try
        {
            var slug = installId == AddonId ? CollectionSync.BaseSlug : installId;
            var rev = RevisionFromJsonPath(jsonPath);
            if (rev == 0 && slug == CollectionSync.BaseSlug) rev = new CollectionSync(SyncCacheDir).LoadState()?.Revision ?? 0;
            if (rev == 0 || _cred is null) return;
            var ids = await CollectionIdsAsync(slug, rev);
            if (VoteStore.IsAuthor(ids?.AuthorMemberId, _myUserId)) return;
            lock (_voteLock)
            {
                var file = VoteStore.Load();
                if (VoteStore.RecordStart(file, slug, rev, ids?.RevisionId ?? 0, DateTime.UtcNow)) VoteStore.Save(file);
            }
        }
        catch (Exception ex) { InstallLog.Info("votes", "couldn't record the install start: " + ex.Message); }
    }

    // ---------- endorse buttons on mods ----------

    /// <summary>One query gives the uploader of every mod in a revision; the user's own mods then lose their Endorse button.</summary>
    private async Task ApplyUploadersAsync(string slug, int revision, List<ArchiveRow> rows, Action refresh)
    {
        if (_cred is null || _myUserId is not long me) return;
        var key = $"{slug}|{revision}";
        if (!_uploaders.TryGetValue(key, out var map))
        {
            try
            {
                using var api = new NexusApiClient(_cred);
                map = await api.GetUploadersAsync(slug, revision);
            }
            catch (Exception ex)
            {
                // adult-content lists, or Nexus unreachable: unknown, so each click checks its own mod instead
                InstallLog.Info("votes", $"uploaders for {slug}: {ex.Message.Split('\n')[0]}");
                map = new();
            }
            _uploaders[key] = map;
        }
        foreach (var r in rows)
            if (r.ModId > 0 && map.TryGetValue(r.ModId, out var u)) { r.Uploader = u; r.Own = !VoteStore.ModEndorseVisible(u, me); }
        refresh();
    }

    private void LoadBaseUploaders()
    {
        if (_archiveRows is { } rows && _myUserId is not null)
            _ = ApplyUploadersAsync(CollectionSync.BaseSlug, RevisionFromJsonPath(_collectionPath), rows, RefreshArchives);
    }

    private List<ArchiveRow>? _addonModRows;

    /// <summary>Fills the right-hand mod list of the add-on page; null or empty shows the muted line instead.</summary>
    private void SetAddonMods(List<ArchiveRow>? rows, string emptyText)
    {
        _addonModRows = rows is { Count: > 0 } ? rows : null;
        PnlAddModsControls.IsVisible = _addonModRows is not null;
        TxtAddModsEmpty.IsVisible = _addonModRows is null;
        TxtAddModsEmpty.Text = emptyText;
        RefreshAddonMods();
    }

    private void RefreshAddonMods()
    {
        if (_addonModRows is null) { LstAddDetMods.ItemsSource = null; TxtAddModsCount.Text = ""; return; }
        var list = FilterSortRows(_addonModRows, TxtAddModFilter.Text, CmbAddModSort.SelectedIndex);
        LstAddDetMods.ItemsSource = list;
        TxtAddModsCount.Text = $"{list.Count:N0} mods";
    }

    private void OnAddModSort(object? sender, SelectionChangedEventArgs e) { if (LstAddDetMods is not null) RefreshAddonMods(); }
    private void OnAddModFilter(object? sender, TextChangedEventArgs e) { if (LstAddDetMods is not null) RefreshAddonMods(); }

    /// <summary>Mod list of an add-on, read from its saved collection.json (the installed revision, else the newest one saved), with Endorse buttons once it is installed.</summary>
    private async Task LoadAddonModsAsync(AddonCard c)
    {
        const string none = "The mod list appears here once this add-on's collection file has been downloaded (install it, or open its page on Nexus).";
        SetAddonMods(null, none);
        var installedAddon = c.InstalledRev is not null;
        var installed = int.TryParse(c.InstalledRev?.TrimStart('r'), out var n) ? n : 0;
        var slugDir = Path.Combine(SyncCacheDir, "collections", c.Slug);
        if (!Directory.Exists(slugDir)) return;
        var best = Directory.EnumerateDirectories(slugDir)
            .Select(d => (Rev: RevisionFromJsonPath(Path.Combine(d, "collection.json")), Json: Path.Combine(d, "collection.json")))
            .Where(x => x.Rev > 0 && File.Exists(x.Json))
            .OrderByDescending(x => x.Rev == installed).ThenByDescending(x => x.Rev).FirstOrDefault();
        if (best.Json is null) return;
        List<ArchiveRow> rows;
        try
        {
            rows = await Task.Run(() => VortexCollectionMapper.Map(best.Json, c.Slug).Mods
                .Select(m => new ArchiveRow(string.IsNullOrWhiteSpace(m.DisplayName) ? m.InstallAs : m.DisplayName,
                    m.Nexus?.FileSize is long b && b > 0 ? SizeText(b) : "?", m.Nexus?.FileSize ?? 0, m.Nexus?.Game, m.Nexus?.ModId ?? 0) { NoEndorse = !installedAddon })
                .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList());
        }
        catch (Exception ex) { InstallLog.Info("addons", $"mod list of {c.Slug}: {ex.Message}"); return; }
        if (_addonDetailCard?.Slug != c.Slug) return;
        SetAddonMods(rows, none);
        if (installedAddon)
            await ApplyUploadersAsync(c.Slug, best.Rev, rows, () => { if (_addonDetailCard?.Slug == c.Slug) RefreshAddonMods(); });
    }
}
