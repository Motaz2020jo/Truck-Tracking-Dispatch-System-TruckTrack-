namespace TruckTrack.Core.Storage;

public interface IPodFileReader
{
    Task<(byte[] Bytes, string MimeType)?> ReadPodImageAsync(
        string photoUrl,
        long maxBytes,
        CancellationToken cancellationToken = default);
}