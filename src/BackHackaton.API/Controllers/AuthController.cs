using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BackHackaton.Application.Auth.Commands;
using BackHackaton.Application.Auth.DTOs;
using BackHackaton.Application.Common.Interfaces;

namespace BackHackaton.API.Controllers;

/// <summary>Authentication — Register, Login, Refresh, 2FA, Email Verification</summary>
public class AuthController : BaseController
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUser;

    public AuthController(IMediator mediator, ICurrentUserService currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    /// <summary>Register a new user account</summary>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new RegisterCommand(
            request.FirstName, request.LastName, request.Email, request.Password), ct);
        return HandleResult(result);
    }

    /// <summary>Login and receive JWT + Refresh token</summary>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new LoginCommand(
            request.Email, request.Password, request.TwoFactorCode,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers["User-Agent"].ToString()), ct);
        return HandleResult(result);
    }

    /// <summary>Refresh access token using a valid refresh token</summary>
    [HttpPost("refresh-token")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new RefreshTokenCommand(request.AccessToken, request.RefreshToken), ct);
        return HandleResult(result);
    }

    /// <summary>Logout and revoke refresh token</summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout([FromBody] string refreshToken, CancellationToken ct)
    {
        var result = await _mediator.Send(new LogoutCommand(_currentUser.UserId!.Value, refreshToken), ct);
        return HandleResult(result);
    }

    /// <summary>Send password reset email</summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new ForgotPasswordCommand(request.Email), ct);
        return HandleResult(result);
    }

    /// <summary>Reset password using token from email</summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new ResetPasswordCommand(
            request.Email, request.Token, request.NewPassword), ct);
        return HandleResult(result);
    }

    /// <summary>Verify email address with token</summary>
    [HttpGet("verify-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token, CancellationToken ct)
    {
        var result = await _mediator.Send(new VerifyEmailCommand(token), ct);
        return HandleResult(result);
    }

    /// <summary>Initiate 2FA setup — returns secret key and QR code URI</summary>
    [Authorize]
    [HttpPost("2fa/enable")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Enable2FA([FromBody] Enable2FARequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new Enable2FACommand(_currentUser.UserId!.Value, request.Password), ct);
        return HandleResult(result);
    }

    /// <summary>Confirm 2FA setup by verifying TOTP code</summary>
    [Authorize]
    [HttpPost("2fa/verify-setup")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Verify2FASetup([FromBody] Verify2FASetupRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new Verify2FASetupCommand(
            _currentUser.UserId!.Value, request.Code, request.SecretKey), ct);
        return HandleResult(result);
    }

    /// <summary>Sign in or register with a Google ID token</summary>
    [HttpPost("google")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new GoogleLoginCommand(
            request.IdToken,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers["User-Agent"].ToString()), ct);
        return HandleResult(result);
    }

    /// <summary>Disable 2FA</summary>
    [Authorize]
    [HttpPost("2fa/disable")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Disable2FA([FromBody] Disable2FARequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new Disable2FACommand(
            _currentUser.UserId!.Value, request.Password, request.Code), ct);
        return HandleResult(result);
    }
}
