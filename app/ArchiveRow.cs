namespace AStoryWealth.Installer;

/// <summary>Row for the Archives list on the mod list detail page.</summary>
public record ArchiveRow(string Name, string Size, long Bytes, string? Game = null, int ModId = 0)
{
    public bool CanEndorse => ModId > 0 && Game is not null;
}
