using Microsoft.AspNetCore.Mvc;
using SwapDigit.Application.Configuration;

namespace SwapDigit.Api.Controllers;

[ApiController]
[Route(ApiConfiguration.Routes.Health)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        application = "SwapDigit Universal Restaurant POS API",
        status = "Healthy",
        timestampUtc = DateTimeOffset.UtcNow
    });
}
