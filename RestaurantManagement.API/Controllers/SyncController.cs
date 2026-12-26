using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SwapDigit.Application.Configuration;
using SwapDigit.Application.Sync;

namespace SwapDigit.Api.Controllers;

[ApiController]
[Authorize]
[Route(ApiConfiguration.Routes.Sync)]
public sealed class SyncController(ISyncService syncService) : ControllerBase
{
    [HttpPost(ApiConfiguration.Routes.SyncPush)]
    public async Task<IActionResult> Push([FromBody] SyncPushRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ownerValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(ownerValue, out var ownerId)) return Unauthorized();
            return Ok(await syncService.PushAsync(request, ownerId, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}
