using TruckTrack.Core.Storage;

namespace TruckTrack.Api.Services;

public class LocalPodFileReader(
    IWebHostEnvironment env,
    ILogger<LocalPodFileReader> logger) : IPodFileReader
{
    public async Task<(byte[] Bytes, string MimeType)?> ReadPodImageAsync(
        string photoUrl,
        long maxBytes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(photoUrl))
            return null;

        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        var webRootFull = Path.GetFullPath(webRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        var cleanRelative = Uri.TryCreate(photoUrl, UriKind.Absolute, out var uri)
            ? uri.AbsolutePath
            : photoUrl;

        cleanRelative = cleanRelative.TrimStart('/', '\\')
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);

        var targetFull = Path.GetFullPath(Path.Combine(webRootFull, cleanRelative));
        if (!targetFull.StartsWith(webRootFull, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Blocked suspicious POD file path outside wwwroot: {PhotoUrl}", photoUrl);
            return null;
        }

        if (!File.Exists(targetFull))
            return null;

        var info = new FileInfo(targetFull);
        if (info.Length == 0 || info.Length > maxBytes)
            return null;

        var mimeType = Path.GetExtension(targetFull).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(mimeType))
            return null;

        var bytes = await File.ReadAllBytesAsync(targetFull, cancellationToken);
        return (bytes, mimeType);
    }
}