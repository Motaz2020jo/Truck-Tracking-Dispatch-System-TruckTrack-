using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Globalization;
using System.Net;
using TruckTrack.Core.Service;
using TruckTrack.Core.Settings;

namespace TruckTrack.Infra.Service;

public class MailKitEmailService(
    IOptions<SmtpSettings> smtpOptions,
    IConfiguration configuration,
    ILogger<MailKitEmailService> logger) : IEmailService
{
    private readonly SmtpSettings _smtpSettings = smtpOptions.Value;

    public async Task SendTripStartedEmailAsync(
        string toEmail,
        string customerName,
        string tripReference,
        string trackingToken,
        DateTime expectedArrivalUtc,
        CancellationToken cancellationToken = default)
    {
        var trackingUrl = BuildTrackingUrl(trackingToken);
        var formattedEta = expectedArrivalUtc.ToString("yyyy-MM-dd HH:mm 'UTC'");
        var subject = $"Shipment On The Way - Trip {tripReference}";

        var htmlBody = $"""
            <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; color: #1f2937;">
              <h2 style="color: #0f172a;">Your Shipment Has Started</h2>
              <p>Hello <strong>{System.Net.WebUtility.HtmlEncode(customerName)}</strong>,</p>
              <p>Your shipment (Reference: <strong>{System.Net.WebUtility.HtmlEncode(tripReference)}</strong>) is now <strong>In Transit</strong>.</p>
              <p><strong>Expected Arrival:</strong> {formattedEta}</p>
              <p style="margin: 24px 0;">
                <a href="{trackingUrl}"
                   style="background-color: #2563eb; color: #ffffff; padding: 12px 20px; text-decoration: none; border-radius: 6px; font-weight: bold;">
                  Track Your Shipment Live
                </a>
              </p>
              <p style="font-size: 13px; color: #4b5563;">
                Or copy and open this link in your browser:<br />
                <a href="{trackingUrl}">{trackingUrl}</a>
              </p>
              <p style="font-size: 12px; color: #6b7280;">
                Note: No login is required. This tracking link remains active for 24 hours after the trip is completed.
              </p>
            </div>
            """;

        var textBody =
            $"Hello {customerName},\n\n" +
            $"Your shipment (Reference: {tripReference}) is now In Transit.\n" +
            $"Expected Arrival: {formattedEta}\n" +
            $"Track your shipment live (no login required): {trackingUrl}\n\n" +
            "Note: This link remains valid for 24 hours after trip completion.";

        await SendEmailInternalAsync(toEmail, customerName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendTripDeliveredEmailAsync(
        string toEmail,
        string customerName,
        string tripReference,
        string trackingToken,
        DateTime deliveredAtUtc,
        CancellationToken cancellationToken = default)
    {
        var trackingUrl = BuildTrackingUrl(trackingToken);
        var formattedDelivered = deliveredAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'");
        var subject = $"Shipment Delivered - Trip {tripReference}";

        var htmlBody = $"""
            <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; color: #1f2937;">
              <h2 style="color: #15803d;">Shipment Delivered</h2>
              <p>Hello <strong>{System.Net.WebUtility.HtmlEncode(customerName)}</strong>,</p>
              <p>All delivery stops for trip <strong>{System.Net.WebUtility.HtmlEncode(tripReference)}</strong> have been completed and confirmed with Proof of Delivery.</p>
              <p><strong>Delivered At:</strong> {formattedDelivered}</p>
              <p style="margin: 20px 0;">
                <a href="{trackingUrl}"
                   style="background-color: #15803d; color: #ffffff; padding: 10px 18px; text-decoration: none; border-radius: 6px; font-weight: bold;">
                  View Trip Summary
                </a>
              </p>
              <p style="font-size: 12px; color: #6b7280;">
                Thank you for choosing TruckTrack.
              </p>
            </div>
            """;

        var textBody =
            $"Hello {customerName},\n\n" +
            $"Your shipment (Reference: {tripReference}) has been delivered at {formattedDelivered}.\n" +
            $"Trip summary link: {trackingUrl}\n\n" +
            "Thank you for choosing TruckTrack.";

        await SendEmailInternalAsync(toEmail, customerName, subject, htmlBody, textBody, cancellationToken);
    }

    private string GetFrontendBaseUrl() =>
    configuration["FrontendBaseUrl"]?.TrimEnd('/') ?? "http://localhost:4200";

    private string BuildTrackingUrl(string trackingToken) =>
        $"{GetFrontendBaseUrl()}/track/{trackingToken}";

    private string BuildPasswordResetUrl(string resetToken) =>
        $"{GetFrontendBaseUrl()}/reset-password?token={Uri.EscapeDataString(resetToken)}";

    private async Task SendEmailInternalAsync(
        string toEmail,
        string toName,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            logger.LogWarning("Skipped sending email '{Subject}' because recipient email is empty.", subject);
            return;
        }

        if (string.IsNullOrWhiteSpace(_smtpSettings.Host))
        {
            logger.LogWarning("Skipped sending email '{Subject}' to {Recipient} because SmtpSettings:Host is not configured.", subject, toEmail);
            return;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_smtpSettings.FromName, _smtpSettings.FromEmail));
            message.To.Add(new MailboxAddress(toName, toEmail.Trim()));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = textBody
            };
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, SecureSocketOptions.Auto, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_smtpSettings.UserName))
            {
                await client.AuthenticateAsync(_smtpSettings.UserName, _smtpSettings.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            logger.LogInformation("Email '{Subject}' sent successfully to {Recipient}.", subject, toEmail);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email '{Subject}' to {Recipient} via SMTP.", subject, toEmail);
        }
    }

    public async Task SendPasswordResetEmailAsync(
    string toEmail,
    string fullName,
    string resetToken,
    DateTime expiresAtUtc,
    CancellationToken cancellationToken = default)
    {
        var resetLink = BuildPasswordResetUrl(resetToken);
        var safeName = WebUtility.HtmlEncode(fullName);
        var formattedExpiry = expiresAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
        const string subject = "Reset Your Password - TruckTrack";

        var htmlBody = $"""
        <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; color: #1f2937;">
          <h2 style="color: #0f172a;">Reset Your TruckTrack Password</h2>
          <p>Hello <strong>{safeName}</strong>,</p>
          <p>We received a request to reset your password. Click the button below to choose a new password:</p>
          <p style="margin: 24px 0;">
            <a href="{resetLink}"
               style="background-color: #2563eb; color: #ffffff; padding: 12px 20px; text-decoration: none; border-radius: 6px; font-weight: bold;">
              Reset Password
            </a>
          </p>
          <p style="font-size: 13px; color: #4b5563;">
            Or copy and open this link in your browser:<br />
            <a href="{resetLink}">{resetLink}</a>
          </p>
          <p style="font-size: 13px; color: #4b5563;">
            This link expires at <strong>{formattedExpiry}</strong> and can only be used once.
          </p>
          <p style="font-size: 12px; color: #6b7280;">
            If you did not request this, you can safely ignore this email.
          </p>
        </div>
        """;

        var textBody =
            $"Hello {fullName},\n\n" +
            "We received a request to reset your TruckTrack password.\n" +
            $"Open this link to choose a new password: {resetLink}\n\n" +
            $"This link expires at {formattedExpiry} and can only be used once.\n\n" +
            "If you did not request this, you can safely ignore this email.";

        await SendEmailInternalAsync(toEmail, fullName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendPodReuploadRequestedEmailAsync(
    string toEmail,
    string driverName,
    string tripReference,
    string stopZoneName,
    string? adminNote,
    CancellationToken cancellationToken = default)
    {
        var myTripsUrl = $"{GetFrontendBaseUrl()}/my-trips";
        var safeDriverName = WebUtility.HtmlEncode(driverName);
        var safeReference = WebUtility.HtmlEncode(tripReference);
        var safeZoneName = WebUtility.HtmlEncode(stopZoneName);
        var safeNoteHtml = string.IsNullOrWhiteSpace(adminNote)
            ? string.Empty
            : $"""<p><strong>Reviewer Note:</strong> {WebUtility.HtmlEncode(adminNote.Trim())}</p>""";
        var noteText = string.IsNullOrWhiteSpace(adminNote)
            ? string.Empty
            : $"Reviewer Note: {adminNote.Trim()}\n";

        var subject = $"Action Required: Re-upload Proof of Delivery - Trip {tripReference}";

        var htmlBody = $"""
        <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; color: #1f2937;">
          <h2 style="color: #b45309;">Please Re-upload Proof of Delivery</h2>
          <p>Hello <strong>{safeDriverName}</strong>,</p>
          <p>
            A dispatcher has requested a clearer Proof of Delivery photo for stop
            <strong>{safeZoneName}</strong> on trip <strong>{safeReference}</strong>.
          </p>
          {safeNoteHtml}
          <p>Your previous photo remains archived for audit purposes. Once you upload the new photo, it will be re-verified automatically.</p>
          <p style="margin: 24px 0;">
            <a href="{myTripsUrl}"
               style="background-color: #d97706; color: #ffffff; padding: 12px 20px; text-decoration: none; border-radius: 6px; font-weight: bold;">
              Open My Trips
            </a>
          </p>
          <p style="font-size: 12px; color: #6b7280;">
            If the button does not work, open: <a href="{myTripsUrl}">{myTripsUrl}</a>
          </p>
        </div>
        """;

        var textBody =
            $"Hello {driverName},\n\n" +
            $"A dispatcher requested a new Proof of Delivery photo for stop '{stopZoneName}' on trip '{tripReference}'.\n" +
            $"{noteText}\n" +
            $"Please open My Trips to upload the replacement photo: {myTripsUrl}\n" +
            "Your previous photo remains archived and the new photo will be re-verified automatically.";

        await SendEmailInternalAsync(toEmail, driverName, subject, htmlBody, textBody, cancellationToken);
    }
}