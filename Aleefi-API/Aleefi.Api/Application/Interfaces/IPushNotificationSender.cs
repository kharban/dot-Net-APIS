namespace Aleefi.Api.Application.Interfaces;

/// <summary>Sends a push notification to a user's registered device(s).</summary>
public interface IPushNotificationSender
{
    Task<bool> SendAsync(int appUserId, string titleEn, string titleAr, string? bodyEn, string? bodyAr, CancellationToken ct = default);
}
