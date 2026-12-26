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

    [Authorize]
    [HttpGet(ApiConfiguration.Routes.Profile)]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var profile = await authenticationService.GetProfileAsync(GetOwnerId(), cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [Authorize]
    [HttpPut(ApiConfiguration.Routes.ProfileImage)]
    [RequestSizeLimit(2 * 1024 * 1024 + 64 * 1024)]
    public async Task<IActionResult> UpdateProfileImage(IFormFile image, CancellationToken cancellationToken)
    {
        if (image is null || image.Length is < 1 or > 2 * 1024 * 1024)
            return BadRequest(new { message = "Select an image smaller than 2 MB." });
        if (image.ContentType is not ("image/jpeg" or "image/png" or "image/webp"))
            return BadRequest(new { message = "Only JPEG, PNG or WebP profile images are supported." });

        await using var stream = new MemoryStream();
        await image.CopyToAsync(stream, cancellationToken);
        var bytes = stream.ToArray();
        if (!IsSupportedImage(bytes))
            return BadRequest(new { message = "The uploaded file is not a valid supported image." });

        await authenticationService.UpdateProfileImageAsync(GetOwnerId(), bytes, cancellationToken);
        return NoContent();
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
    public IActionResult Logout() =>
        Ok(new { message = "Signed out. The client must clear its locally stored access token." });

    private static bool IsSupportedImage(byte[] bytes) =>
        bytes.Length >= 12 &&
        ((bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) ||
         (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) ||
         (bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
          bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50));

    private Guid GetOwnerId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var ownerId)
            ? ownerId
            : throw new UnauthorizedAccessException("The access token does not contain a valid owner identifier.");
    }
}