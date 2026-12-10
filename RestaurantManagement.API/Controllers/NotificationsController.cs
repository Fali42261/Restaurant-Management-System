using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.API.Infrastructure;

namespace RestaurantManagement.API.Controllers;

[Authorize, Route("api/v1/notifications")]
public sealed class NotificationsController(SqlDataAccess db) : ApiControllerBase(db)
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int pageSize = 50)
    {
        var take = Math.Clamp(pageSize, 1, 100);
        var rows = await Db.QueryAsync(@"
SELECT TOP (@Take)
       n.NotificationId,n.NotificationType,n.Title,n.Message,
       n.RelatedEntityType,n.RelatedEntityId,n.CreatedDate,
       CAST(CASE WHEN r.NotificationReadId IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead
FROM dbo.Notifications n
LEFT JOIN dbo.NotificationReads r
  ON r.NotificationId=n.NotificationId AND r.UserId=@UserId
WHERE n.RestaurantId=@RestaurantId AND n.IsDeleted=0
ORDER BY n.CreatedDate DESC,n.NotificationId DESC;",
            P("@Take", take), P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId));
        var unread = await Db.ScalarAsync(@"
SELECT COUNT_BIG(1)
FROM dbo.Notifications n
WHERE n.RestaurantId=@RestaurantId AND n.IsDeleted=0
AND NOT EXISTS(SELECT 1 FROM dbo.NotificationReads r WHERE r.NotificationId=n.NotificationId AND r.UserId=@UserId);",
            P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId));
        return Success(new { items = rows, unreadCount = Convert.ToInt64(unread ?? 0) });
    }

    [HttpPut("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id)
    {
        if (id <= 0) return BadRequest(new { success = false, message = "Invalid notification." });
        var affected = await Db.ExecuteAsync(@"
INSERT dbo.NotificationReads(NotificationId,UserId)
SELECT n.NotificationId,@UserId
FROM dbo.Notifications n
WHERE n.NotificationId=@Id AND n.RestaurantId=@RestaurantId AND n.IsDeleted=0
AND NOT EXISTS(SELECT 1 FROM dbo.NotificationReads r WHERE r.NotificationId=n.NotificationId AND r.UserId=@UserId);",
            P("@Id", id), P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId));
        var exists = await Db.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.Notifications WHERE NotificationId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            P("@Id", id), P("@RestaurantId", CurrentRestaurantId));
        if (Convert.ToInt32(exists ?? 0) == 0) return NotFound();
        return Success(new { markedRead = true, inserted = affected > 0 });
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await Db.ExecuteAsync(@"
INSERT dbo.NotificationReads(NotificationId,UserId)
SELECT n.NotificationId,@UserId
FROM dbo.Notifications n
WHERE n.RestaurantId=@RestaurantId AND n.IsDeleted=0
AND NOT EXISTS(SELECT 1 FROM dbo.NotificationReads r WHERE r.NotificationId=n.NotificationId AND r.UserId=@UserId);",
            P("@RestaurantId", CurrentRestaurantId), P("@UserId", CurrentUserId));
        return Success(new { markedAllRead = true });
    }
}
