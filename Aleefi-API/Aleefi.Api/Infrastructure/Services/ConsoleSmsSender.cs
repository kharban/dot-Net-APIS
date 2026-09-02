using Aleefi.Api.Application.Interfaces;

namespace Aleefi.Api.Infrastructure.Services;

/// <summary>
/// Sandbox SMS sender: logs the OTP message to the console/log stream instead of dispatching
/// a real SMS, so the API is fully demoable without any external account.
///
/// PRODUCTION WIRING: replace this implementation with a call to a KSA-licensed SMS aggregator
/// (e.g. Unifonic, Msegat, or Taqnyat — all offer OTP-optimized sender IDs and are commonly
/// used by Saudi apps for regulatory/deliverability reasons over generic providers like Twilio).
/// Register the real implementation in Program.cs:
///   builder.Services.AddScoped&lt;ISmsSender, UnifonicSmsSender&gt;();
/// and read the aggregator's API key/sender-id from configuration/environment, never from source.
/// </summary>
public class ConsoleSmsSender : ISmsSender
{
    private readonly ILogger<ConsoleSmsSender> _logger;

    public ConsoleSmsSender(ILogger<ConsoleSmsSender> logger)
    {
        _logger = logger;
    }

    public Task<bool> SendAsync(string phoneNumberE164, string message, CancellationToken ct = default)
    {
        _logger.LogInformation("[MOCK SMS] To: {Phone} | Message: {Message}", phoneNumberE164, message);
        return Task.FromResult(true);
    }
}
