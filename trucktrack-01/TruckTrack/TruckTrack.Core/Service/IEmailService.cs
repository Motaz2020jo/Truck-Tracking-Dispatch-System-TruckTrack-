namespace TruckTrack.Core.Service;

public interface IEmailService
{
    Task SendTripStartedEmailAsync(
        string toEmail,
        string customerName,
        string tripReference,
        string trackingToken,
        DateTime expectedArrivalUtc,
        CancellationToken cancellationToken = default);

    Task SendTripDeliveredEmailAsync(
        string toEmail,
        string customerName,
        string tripReference,
        string trackingToken,
        DateTime deliveredAtUtc,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetEmailAsync(
        string toEmail,
        string fullName,
        string resetToken,
        DateTime expiresAtUtc,
        CancellationToken cancellationToken = default);

    Task SendPodReuploadRequestedEmailAsync(
    string toEmail,
    string driverName,
    string tripReference,
    string stopZoneName,
    string? adminNote,
    CancellationToken cancellationToken = default);
}