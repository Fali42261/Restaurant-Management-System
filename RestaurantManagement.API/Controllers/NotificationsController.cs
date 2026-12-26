using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;
using RestaurantManagement.API.Services;

namespace RestaurantManagement.API.Controllers;

[Authorize, Route("api/v1/notifications")]
public sealed class NotificationsController(SqlDataAccess db, NotificationService notifications) : ApiControllerBase(db)
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int pageSize = 50) =>
        Success(await notifications.GetForUserAsync(CurrentRestaurantId, CurrentUserId, pageSize));

    [HttpPut("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id)
    {
        var result = await notifications.MarkReadAsync(CurrentRestaurantId, CurrentUserId, id);
        return result switch
        {
            NotificationOperation.Invalid => BadRequest(new { success = false, message = "Invalid notification." }),
            NotificationOperation.NotFound => NotFound(),
            _ => Success(new { markedRead = true, inserted = result == NotificationOperation.MarkedRead })
        };
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await notifications.MarkAllReadAsync(CurrentRestaurantId, CurrentUserId);
        return Success(new { markedAllRead = true });
    }
}
