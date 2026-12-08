namespace AStoryWealth.Installer;

/// <summary>Row for the Archives list on the mod list detail page.</summary>
public record ArchiveRow(string Name, string Size, long Bytes, string? Game = null, int ModId = 0)
{
    /// <summary>The mod's uploader (Nexus member id) when known; 0 otherwise.</summary>
    public long Uploader { get; set; }
    /// <summary>True when the uploader is the signed-in user: no Endorse button on their own mod.</summary>
    public bool Own { get; set; }
    /// <summary>True for the mod list of an add-on that is not installed yet: nothing to endorse until it was downloaded.</summary>
    public bool NoEndorse { get; set; }
    public bool CanEndorse => ModId > 0 && Game is not null && !Own && !NoEndorse;
}
