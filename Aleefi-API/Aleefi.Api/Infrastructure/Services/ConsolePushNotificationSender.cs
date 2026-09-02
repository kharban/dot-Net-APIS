using Aleefi.Api.Application.Interfaces;

namespace Aleefi.Api.Infrastructure.Services;

/// <summary>
/// Sandbox push sender: logs the notification instead of dispatching to a device. The
/// corresponding <c>Notification</c> row is still persisted by the caller so the in-app
/// notification center works regardless of this mock.
///
/// PRODUCTION WIRING: replace with Firebase Cloud Messaging (FCM) for Android and APNs (or
/// FCM's iOS bridge) for iOS — store each device's push token against the AppUser and call
/// the provider's REST/SDK API here using server credentials from configuration/environment.
/// Register the real implementation in Program.cs:
///   builder.Services.AddScoped&lt;IPushNotificationSender, FcmPushNotificationSender&gt;();
/// </summary>
public class ConsolePushNotificationSender : IPushNotificationSender
{
    private readonly ILogger<ConsolePushNotificationSender> _logger;

    public ConsolePushNotificationSender(ILogger<ConsolePushNotificationSender> logger)
    {
        _logger = logger;
    }

    public Task<bool> SendAsync(int appUserId, string titleEn, string titleAr, string? bodyEn, string? bodyAr, CancellationToken ct = default)
    {
        _logger.LogInformation("[MOCK PUSH] To user {UserId} | {TitleEn} / {TitleAr}", appUserId, titleEn, titleAr);
        return Task.FromResult(true);
    }
}
