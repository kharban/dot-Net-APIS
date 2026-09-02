using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aleefi.Api.Controllers.App;

/// <summary>Phone + OTP authentication for Customers and Providers.</summary>
[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth)
    {
        _auth = auth;
    }

    /// <summary>Requests a one-time password to the given +966 phone number.</summary>
    [HttpPost("otp/request")]
    public async Task<ActionResult<RequestOtpResponse>> RequestOtp([FromBody] RequestOtpRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            return BadRequest("Phone number is required.");

        var result = await _auth.RequestOtpAsync(request, ct);
        return Ok(result);
    }

    /// <summary>Verifies the OTP and returns a JWT. Creates the Customer/Provider profile on first verification.</summary>
    [HttpPost("otp/verify")]
    public async Task<ActionResult<AuthResult>> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken ct)
    {
        var result = await _auth.VerifyOtpAsync(request, ct);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}
