using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Service;

public interface IPodVerificationClient
{
    Task<PodVerificationClientResult> VerifyPodImageAsync(
        byte[] imageBytes,
        string mimeType,
        string submittedReceiverName,
        string expectedCustomerName,
        string? expectedZoneName,
        DateTime? arrivedAtUtc,
        CancellationToken cancellationToken = default);
}