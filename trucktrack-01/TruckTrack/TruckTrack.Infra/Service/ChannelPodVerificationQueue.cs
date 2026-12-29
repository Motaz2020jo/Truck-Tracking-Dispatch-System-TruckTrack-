using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.Service;
using TruckTrack.Core.Settings;

namespace TruckTrack.Infra.Service;

public class ChannelPodVerificationQueue : IPodVerificationQueue
{
    private readonly Channel<PodVerificationJob> _channel;
    private readonly ILogger<ChannelPodVerificationQueue> _logger;

    public ChannelPodVerificationQueue(
        IOptions<GeminiSettings> options,
        ILogger<ChannelPodVerificationQueue> logger)
    {
        _logger = logger;
        var capacity = Math.Max(20, options.Value.QueueCapacity);

        _channel = Channel.CreateBounded<PodVerificationJob>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public bool TryEnqueue(PodVerificationJob job)
    {
        var added = _channel.Writer.TryWrite(job);
        if (!added)
        {
            _logger.LogWarning(
                "POD verification queue is full; job for history {HistoryId} will require retry or restart recovery.",
                job.PodUploadHistoryId);
        }
        return added;
    }

    public IAsyncEnumerable<PodVerificationJob> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}