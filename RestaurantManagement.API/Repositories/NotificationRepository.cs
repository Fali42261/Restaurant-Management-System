using RestaurantManagement.API.Infrastructure;

namespace RestaurantManagement.API.Repositories;

public interface INotificationRepository
{
    Task<List<Dictionary<string, object?>>> GetLatestAsync(int restaurantId, int userId, int take);
    Task<long> CountUnreadAsync(int restaurantId, int userId);
    Task<bool> ExistsAsync(int restaurantId, long notificationId);
    Task<int> MarkReadAsync(int userId, int restaurantId, long notificationId);
    Task MarkAllReadAsync(int restaurantId, int userId);
}

public sealed class NotificationRepository(ISqlRepository sql) : INotificationRepository
{
    public Task<List<Dictionary<string, object?>>> GetLatestAsync(int restaurantId, int userId, int take) =>
        sql.QueryAsync(@"
SELECT TOP (@Take)
       n.NotificationId,n.NotificationType,n.Title,n.Message,
       n.RelatedEntityType,n.RelatedEntityId,n.CreatedDate,
       CAST(CASE WHEN r.NotificationReadId IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead
FROM dbo.Notifications n
LEFT JOIN dbo.NotificationReads r
  ON r.NotificationId=n.NotificationId AND r.UserId=@UserId
WHERE n.RestaurantId=@RestaurantId AND n.IsDeleted=0
ORDER BY n.CreatedDate DESC,n.NotificationId DESC;",
            SqlDataAccess.P("@Take", take), SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@UserId", userId));

    public async Task<long> CountUnreadAsync(int restaurantId, int userId) =>
        Convert.ToInt64(await sql.ScalarAsync(@"
SELECT COUNT_BIG(1)
FROM dbo.Notifications n
WHERE n.RestaurantId=@RestaurantId AND n.IsDeleted=0
AND NOT EXISTS(SELECT 1 FROM dbo.NotificationReads r WHERE r.NotificationId=n.NotificationId AND r.UserId=@UserId);",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@UserId", userId)) ?? 0);

    public async Task<bool> ExistsAsync(int restaurantId, long notificationId) =>
        Convert.ToInt32(await sql.ScalarAsync(
            "SELECT COUNT(1) FROM dbo.Notifications WHERE NotificationId=@Id AND RestaurantId=@RestaurantId AND IsDeleted=0",
            SqlDataAccess.P("@Id", notificationId), SqlDataAccess.P("@RestaurantId", restaurantId)) ?? 0) > 0;

    public Task<int> MarkReadAsync(int userId, int restaurantId, long notificationId) =>
        sql.ExecuteAsync(@"
INSERT dbo.NotificationReads(NotificationId,UserId)
SELECT n.NotificationId,@UserId
FROM dbo.Notifications n
WHERE n.NotificationId=@Id AND n.RestaurantId=@RestaurantId AND n.IsDeleted=0
AND NOT EXISTS(SELECT 1 FROM dbo.NotificationReads r WHERE r.NotificationId=n.NotificationId AND r.UserId=@UserId);",
            SqlDataAccess.P("@Id", notificationId), SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@UserId", userId));

    public Task MarkAllReadAsync(int restaurantId, int userId) =>
        sql.ExecuteAsync(@"
INSERT dbo.NotificationReads(NotificationId,UserId)
SELECT n.NotificationId,@UserId
FROM dbo.Notifications n
WHERE n.RestaurantId=@RestaurantId AND n.IsDeleted=0
AND NOT EXISTS(SELECT 1 FROM dbo.NotificationReads r WHERE r.NotificationId=n.NotificationId AND r.UserId=@UserId);",
            SqlDataAccess.P("@RestaurantId", restaurantId), SqlDataAccess.P("@UserId", userId));
}
