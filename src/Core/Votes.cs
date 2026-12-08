using System.Text.Json;

namespace AStoryWealth.Core;

/// <summary>One revision of a collection the user installed, and whether they have said how it went.</summary>
public sealed class VoteRecord
{
    public string Slug { get; set; } = "";
    public int Revision { get; set; }
    /// <summary>Nexus revision id; 0 until it is looked up.</summary>
    public long RevisionId { get; set; }
    public DateTime StartedUtc { get; set; }
    public bool Voted { get; set; }
    /// <summary>"positive" or "negative" once voted.</summary>
    public string? Rating { get; set; }
}

public sealed class VoteFile
{
    public List<VoteRecord> Records { get; set; } = [];
}

/// <summary>
/// Pending and given revision votes, in %LOCALAPPDATA%\AStoryWealth\votes.json. Like Vortex, a vote is recorded when an install of a
/// revision starts and can be given once the user has had time to try it.
/// </summary>
public static class VoteStore
{
    /// <summary>How long after an install starts the user may rate the revision. Vortex waits 48 hours; we use the same.</summary>
    public static readonly TimeSpan VoteDelay = TimeSpan.FromHours(48);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AStoryWealth", "votes.json");

    /// <summary>A missing or unreadable file gives an empty list.</summary>
    public static VoteFile Load(string? path = null)
    {
        try
        {
            path ??= DefaultPath;
            if (!File.Exists(path)) return new();
            var f = JsonSerializer.Deserialize<VoteFile>(File.ReadAllText(path), Json);
            return new VoteFile { Records = f?.Records?.Where(r => r is not null).ToList() ?? [] };
        }
        catch { return new(); }
    }

    public static void Save(VoteFile file, string? path = null)
    {
        try
        {
            path ??= DefaultPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(file, Json));
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception ex) { InstallLog.Warn("votes", "couldn't save votes.json: " + ex.Message); }
    }

    public static VoteRecord? Find(VoteFile file, string slug, int revision) =>
        file.Records.FirstOrDefault(r => string.Equals(r.Slug, slug, StringComparison.OrdinalIgnoreCase) && r.Revision == revision);

    /// <summary>Notes that an install of this revision started. A revision that already has a record keeps it (its clock does not restart). Returns true when a record was added.</summary>
    public static bool RecordStart(VoteFile file, string slug, int revision, long revisionId, DateTime nowUtc)
    {
        if (revision <= 0 || Find(file, slug, revision) is not null) return false;
        file.Records.Add(new VoteRecord { Slug = slug, Revision = revision, RevisionId = revisionId, StartedUtc = nowUtc });
        return true;
    }

    public enum VoteKind { Hidden, Waiting, Ask, Voted }

    /// <param name="Until">For Waiting: when the vote opens (UTC).</param>
    public readonly record struct VoteState(VoteKind Kind, DateTime? Until = null, string? Rating = null);

    /// <summary>
    /// What the vote row shows. Only for a signed-in user, who is not the collection's author, and only for the revision that is
    /// installed. Before <see cref="VoteDelay"/> has passed it waits; once voted it keeps the answer.
    /// </summary>
    public static VoteState Decide(VoteRecord? record, DateTime nowUtc, int? installedRevision, bool isAuthor, bool signedIn)
    {
        if (record is null || !signedIn || isAuthor || installedRevision != record.Revision) return new(VoteKind.Hidden);
        if (record.Voted) return new(VoteKind.Voted, null, record.Rating);
        var opens = record.StartedUtc + VoteDelay;
        return nowUtc < opens ? new(VoteKind.Waiting, opens) : new(VoteKind.Ask);
    }

    public enum CollectionButtons { Hidden, SignedOut, Ready }

    /// <summary>
    /// Endorse and vote controls for a collection page. The author can neither endorse nor rate their own collection, and when
    /// the author or the user's own id is not known they stay hidden rather than risk it. Signed out: shown but disabled.
    /// </summary>
    public static CollectionButtons ButtonsFor(bool signedIn, long? authorMemberId, long? myUserId)
    {
        if (!signedIn) return CollectionButtons.SignedOut;
        if (authorMemberId is null || myUserId is null || authorMemberId == myUserId) return CollectionButtons.Hidden;
        return CollectionButtons.Ready;
    }

    /// <summary>True when the author is known and is this user.</summary>
    public static bool IsAuthor(long? authorMemberId, long? myUserId) => authorMemberId is not null && authorMemberId == myUserId;

    /// <summary>Whether a mod's Endorse button shows: hidden only for the user's own mod (uploader known and equal). An unknown uploader keeps it, and the click checks.</summary>
    public static bool ModEndorseVisible(long? uploaderMemberId, long? myUserId) => !IsAuthor(uploaderMemberId, myUserId);

    public enum ModClick { Allow, OwnMod, CantCheck }

    /// <summary>What a click on a mod's Endorse does once the uploader has been looked up (null when that failed): own mod and unknown both refuse.</summary>
    public static ModClick ModClickCheck(long? uploaderMemberId, long? myUserId) =>
        uploaderMemberId is null || myUserId is null ? ModClick.CantCheck : uploaderMemberId == myUserId ? ModClick.OwnMod : ModClick.Allow;
}
