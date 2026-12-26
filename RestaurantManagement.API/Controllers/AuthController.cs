using Microsoft.AspNetCore.Mvc;
using SwapDigit.Application.Configuration;
using SwapDigit.Api.Services;

namespace SwapDigit.Api.Controllers;

[ApiController]
[Route(ApiConfiguration.Routes.Auth)]
public sealed class AuthController(IAuthenticationService authenticationService) : ControllerBase
{
    [HttpPost(ApiConfiguration.Routes.Login)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(request.Email, request.Password, cancellationToken);
        return result is null ? Unauthorized(new { message = "Invalid email or password." }) : Ok(result);
    }
}

public sealed record LoginRequest(string Email, string Password);
