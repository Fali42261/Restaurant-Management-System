using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapDigit.Application.Configuration;
using SwapDigit.Api.Services;
using SwapDigit.Infrastructure.Repositories;

namespace SwapDigit.Api.Controllers;

[ApiController]
[Route(ApiConfiguration.Routes.Auth)]
public sealed class AuthController(IAuthenticationService authenticationService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost(ApiConfiguration.Routes.RegisterOwner)]
    public async Task<IActionResult> RegisterOwner([FromBody] RegisterOwnerRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await authenticationService.RegisterOwnerAsync(request, cancellationToken)); }
        catch (OwnerAlreadyExistsException ex) { return Conflict(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [AllowAnonymous]
    [HttpPost(ApiConfiguration.Routes.Login)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(request.Identifier, request.Password, cancellationToken);
        return result is null ? Unauthorized(new { message = "Invalid email/mobile number or password." }) : Ok(result);
    }

    [AllowAnonymous]
    [HttpPost(ApiConfiguration.Routes.Refresh)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.RefreshAsync(request.RefreshToken, cancellationToken);
        return result is null
            ? Unauthorized(new { message = "Refresh session is invalid, expired or revoked. Please sign in again." })
            : Ok(result);
    }

    [AllowAnonymous]
    [HttpPost(ApiConfiguration.Routes.RequestPasswordResetOtp)]
    public async Task<IActionResult> RequestPasswordResetOtp([FromBody] RequestPasswordResetOtpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await authenticationService.RequestPasswordResetOtpAsync(request.Email, cancellationToken);
            return Ok(new { message = "If an active account exists for that email, a verification code has been sent." });
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = ex.Message }); }
    }

    [AllowAnonymous]
    [HttpPost(ApiConfiguration.Routes.VerifyPasswordResetOtp)]
    public async Task<IActionResult> VerifyPasswordResetOtp([FromBody] VerifyPasswordResetOtpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var resetToken = await authenticationService.VerifyPasswordResetOtpAsync(request, cancellationToken);
            return resetToken is null
                ? BadRequest(new { message = "The verification code is invalid, expired or has reached the maximum number of attempts." })
                : Ok(new { resetToken });
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [AllowAnonymous]
    [HttpPost(ApiConfiguration.Routes.ResetPassword)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await authenticationService.CompletePasswordResetAsync(request, cancellationToken);
            return Ok(new { message = "Password reset successfully. Please sign in with your new password." });
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize]
    [HttpGet(ApiConfiguration.Routes.Profile)]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var profile = await authenticationService.GetProfileAsync(GetOwnerId(), cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [Authorize]
    [HttpPost(ApiConfiguration.Routes.ChangePassword)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await authenticationService.ChangePasswordAsync(GetOwnerId(), request, cancellationToken);
            return NoContent();
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (UnauthorizedAccessException ex) { return Unauthorized(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [Authorize]
    [HttpPost(ApiConfiguration.Routes.Logout)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await authenticationService.RevokeSessionsAsync(GetOwnerId(), cancellationToken);
        return Ok(new { message = "All active sessions have been signed out." });
    }

    private Guid GetOwnerId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var ownerId)
            ? ownerId
            : throw new UnauthorizedAccessException("The access token does not contain a valid owner identifier.");
    }
}