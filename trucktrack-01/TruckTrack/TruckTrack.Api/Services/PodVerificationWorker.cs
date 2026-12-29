using System.Text.Json;
using Microsoft.Extensions.Options;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Enums;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Service;
using TruckTrack.Core.Settings;
using TruckTrack.Core.Storage;
using System.Globalization;

namespace TruckTrack.Api.Services;

public class PodVerificationWorker(
    IPodVerificationQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<GeminiSettings> options,
    ILogger<PodVerificationWorker> logger) : BackgroundService
{
    private readonly GeminiSettings _settings = options.Value;
    private static readonly string[] SupportedDateFormats =
    [
        "yyyy-MM-dd",
        "dd/MM/yyyy",
        "d/M/yyyy",
        "dd-MM-yyyy",
        "dd/MM/yy",
        "MM/dd/yyyy"
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RequeuePendingJobsAsync(stoppingToken);

        await foreach (var job in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessJobAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error processing POD verification job for history {HistoryId}.", job.PodUploadHistoryId);
            }
        }
    }

    private async Task RequeuePendingJobsAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var tripRepo = scope.ServiceProvider.GetRequiredService<ITripRepository>();
            var pendingIds = await tripRepo.GetPendingPodHistoryIdsAsync(stoppingToken);

            foreach (var id in pendingIds)
            {
                queue.TryEnqueue(new PodVerificationJob(id));
            }

            if (pendingIds.Count > 0)
            {
                logger.LogInformation("Recovered {Count} pending POD verification job(s) on startup.", pendingIds.Count);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to recover pending POD verification jobs on startup.");
        }
    }

    private async Task ProcessJobAsync(PodVerificationJob job, CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var tripRepo = scope.ServiceProvider.GetRequiredService<ITripRepository>();
        var fileReader = scope.ServiceProvider.GetRequiredService<IPodFileReader>();
        var aiClient = scope.ServiceProvider.GetRequiredService<IPodVerificationClient>();

        var history = await tripRepo.GetPodUploadHistoryByIdAsync(job.PodUploadHistoryId, stoppingToken);
        if (history is null || history.VerificationStatus != PodVerificationStatus.Pending)
            return;

        var imageData = await fileReader.ReadPodImageAsync(history.PhotoUrl, _settings.MaxImageBytes, stoppingToken);
        if (imageData is null)
        {
            ApplyUnavailable(history, ["Stored POD image is missing, unsupported, or exceeds the size limit."]);
            await tripRepo.SaveChangesAsync(stoppingToken);
            return;
        }

        var trip = history.TripStop.Trip;
        var aiResult = await aiClient.VerifyPodImageAsync(
            imageData.Value.Bytes,
            imageData.Value.MimeType,
            history.SubmittedReceiverName,
            trip.CustomerName,
            history.TripStop.Zone?.Name,
            history.TripStop.ArrivedAt,
            stoppingToken);

        if (!aiResult.Success || aiResult.Assessment is null)
        {
            ApplyUnavailable(history, [aiResult.FailureReason ?? "AI verification is unavailable."]);
            await tripRepo.SaveChangesAsync(stoppingToken);
            return;
        }

        var assessment = aiResult.Assessment;
        assessment.Reasons ??= new List<string>();

        ApplyDeterministicDateCheck(assessment, history.TripStop.ArrivedAt);

        var (status, reasons) = EvaluateDecision(assessment, _settings.MinConfidence);
        var now = DateTime.UtcNow;

        history.VerificationStatus = status;
        history.IsClearImage = assessment.IsClearImage;
        history.IsDeliveryRelated = assessment.IsDeliveryRelated;
        history.HasPackageOrSlip = assessment.HasPackageOrSlip;
        history.ExtractedReceiverName = TrimTo(assessment.ExtractedReceiverName, 150);
        history.ExtractedDate = TrimTo(assessment.ExtractedDate, 50);
        history.NameMatch = assessment.NameMatch;
        history.DateMatch = assessment.DateMatch;
        history.Confidence = assessment.Confidence;
        history.VerificationReasonsJson = TrimTo(JsonSerializer.Serialize(reasons), 2000);
        history.VerifiedAt = now;

        var isLatestAttempt = history.AttemptNumber == history.TripStop.LatestPodAttemptNumber;

        // Only update TripStop snapshot if this history entry is still the latest attempt
        if (isLatestAttempt)
        {
            history.TripStop.PodVerificationStatus = status;
            history.TripStop.PodVerificationNotes = TrimTo(string.Join(" | ", reasons), 2000);
            history.TripStop.PodVerifiedAt = now;
        }

        await tripRepo.SaveChangesAsync(stoppingToken);

        if (status == PodVerificationStatus.Flagged && isLatestAttempt)
        {
            try
            {
                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                await notificationService.NotifyPodFlaggedAsync(
                    history.TripStop.Trip,
                    history.TripStop,
                    reasons,
                    stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(
                    ex,
                    "Failed to send Flagged POD notification for TripStop {TripStopId}, History {HistoryId}.",
                    history.TripStopId,
                    history.Id);
            }
        }
    }

    private static void ApplyDeterministicDateCheck(PodVisionAssessment assessment, DateTime? arrivedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(assessment.ExtractedDate) || !arrivedAtUtc.HasValue)
            return;

        var rawDate = assessment.ExtractedDate.Trim();
        var parsed = DateOnly.TryParseExact(
                         rawDate,
                         SupportedDateFormats,
                         CultureInfo.InvariantCulture,
                         DateTimeStyles.None,
                         out var slipDate)
                     || DateOnly.TryParse(rawDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out slipDate);

        if (!parsed)
            return;

        var tz = ResolveJordanTimeZone();
        var arrivalLocal = TimeZoneInfo.ConvertTimeFromUtc(arrivedAtUtc.Value.ToUniversalTime(), tz);
        var arrivalDate = DateOnly.FromDateTime(arrivalLocal);
        var diffDays = Math.Abs(slipDate.DayNumber - arrivalDate.DayNumber);

        if (diffDays > 1 && assessment.DateMatch != PodMatchResult.Mismatch)
        {
            assessment.DateMatch = PodMatchResult.Mismatch;
            assessment.Reasons.Add(
                $"Extracted date '{slipDate:yyyy-MM-dd}' differs from stop arrival date '{arrivalDate:yyyy-MM-dd}' by {diffDays} day(s).");
        }
    }

    private static TimeZoneInfo ResolveJordanTimeZone()
    {
        foreach (var id in new[] { "Asia/Amman", "Jordan Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("UTC+3", TimeSpan.FromHours(3), "UTC+3", "UTC+3");
    }

    private static (PodVerificationStatus Status, List<string> Reasons) EvaluateDecision(
        PodVisionAssessment a,
        double minConfidence)
    {
        var reasons = a.Reasons
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Take(8)
            .ToList();

        var isFlagged = false;

        if (!a.IsClearImage)
        {
            isFlagged = true;
            if (!reasons.Any()) reasons.Add("Image is blurry, dark, or unclear.");
        }

        if (!a.IsDeliveryRelated)
        {
            isFlagged = true;
            reasons.Add("Photo does not appear to be related to a delivery.");
        }

        if (!a.HasPackageOrSlip)
        {
            isFlagged = true;
            reasons.Add("No visible package or signed delivery slip detected.");
        }

        if (a.NameMatch == PodMatchResult.Mismatch)
        {
            isFlagged = true;
            reasons.Add("Receiver name on the slip does not match the submitted receiver name.");
        }

        if (a.CustomerMatch == PodMatchResult.Mismatch)
        {
            isFlagged = true;
            var label = string.IsNullOrWhiteSpace(a.ExtractedCustomerName)
                ? "Customer/company name on the slip does not match the trip customer."
                : $"Customer/company '{a.ExtractedCustomerName}' on the slip does not match the trip customer.";
            reasons.Add(label);
        }

        if (a.DateMatch == PodMatchResult.Mismatch)
        {
            isFlagged = true;
            reasons.Add("Date on the slip does not align with the stop arrival date.");
        }

        if (a.Confidence < minConfidence)
        {
            isFlagged = true;
            reasons.Add($"Model confidence ({a.Confidence:P0}) is below the threshold ({minConfidence:P0}).");
        }

        if (!isFlagged)
        {
            if (a.NameMatch == PodMatchResult.NotReadable)
            {
                reasons.Add("Clear package detected; no legible signed slip visible for receiver name cross-check.");
            }
            return (PodVerificationStatus.Verified, reasons.Distinct().ToList());
        }

        return (PodVerificationStatus.Flagged, reasons.Distinct().ToList());
    }

    private static void ApplyUnavailable(PodUploadHistory history, List<string> reasons)
    {
        var now = DateTime.UtcNow;
        history.VerificationStatus = PodVerificationStatus.Unavailable;
        history.VerificationReasonsJson = TrimTo(JsonSerializer.Serialize(reasons), 2000);
        history.VerifiedAt = now;

        if (history.AttemptNumber == history.TripStop.LatestPodAttemptNumber)
        {
            history.TripStop.PodVerificationStatus = PodVerificationStatus.Unavailable;
            history.TripStop.PodVerificationNotes = TrimTo(string.Join(" | ", reasons), 2000);
            history.TripStop.PodVerifiedAt = now;
        }
    }

    private static string? TrimTo(string? value, int maxLen) =>
        string.IsNullOrEmpty(value) ? value : (value.Length <= maxLen ? value : value[..maxLen]);
}