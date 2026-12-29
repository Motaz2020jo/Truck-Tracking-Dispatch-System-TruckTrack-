using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Service;

public interface IPodVerificationQueue
{
    bool TryEnqueue(PodVerificationJob job);
    IAsyncEnumerable<PodVerificationJob> ReadAllAsync(CancellationToken cancellationToken);
}