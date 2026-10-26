using System.Security.Cryptography;

namespace AStoryWealth.Core;

/// <summary>
/// A file that doesn't come from Nexus. The installer never downloads it: it says where to get it, waits for the person to put
/// it in a folder, and takes it only if its md5 (and size, when known) match what the list expects.
/// </summary>
public sealed record ExternalFileRequest(string Name, string Md5, long Size = 0, string? Url = null);

public static class ExternalFile
{
    /// <summary>The first file in <paramref name="folder"/> (top level only) that is the requested one, or null. Names don't matter, the md5 does.</summary>
    public static string? Find(string folder, ExternalFileRequest want, CancellationToken ct = default)
    {
        if (!Directory.Exists(folder) || string.IsNullOrWhiteSpace(want.Md5)) return null;
        foreach (var f in Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (want.Size > 0 && new FileInfo(f).Length != want.Size) continue;
                using var md5 = MD5.Create();
                using var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (Convert.ToHexString(md5.ComputeHash(fs)).Equals(want.Md5, StringComparison.OrdinalIgnoreCase)) return f;
            }
            catch (IOException) { }               // still being written or locked: look again next time
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }

    /// <summary>Only http(s) addresses are ever opened for the person to read; anything else from a list is ignored.</summary>
    public static bool IsSafeUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
}
