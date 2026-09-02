namespace Aleefi.Api.Application.Interfaces;

/// <summary>Sends SMS messages (OTP codes) to a phone number.</summary>
public interface ISmsSender
{
    /// <summary>Sends <paramref name="message"/> to <paramref name="phoneNumberE164"/> (e.g. +9665XXXXXXXX).</summary>
    Task<bool> SendAsync(string phoneNumberE164, string message, CancellationToken ct = default);
}
