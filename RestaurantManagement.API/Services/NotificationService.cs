using RestaurantManagement.API.Repositories;

namespace RestaurantManagement.API.Services;

public enum NotificationOperation { Invalid, NotFound, AlreadyRead, MarkedRead }

public sealed class NotificationService(INotificationRepository repository)
{
    public async Task<object> GetForUserAsync(int restaurantId, int userId, int pageSize)
    {
        var take = Math.Clamp(pageSize, 1, 100);
        var items = await repository.GetLatestAsync(restaurantId, userId, take);
        var unreadCount = await repository.CountUnreadAsync(restaurantId, userId);
        return new { items, unreadCount };
    }

    public async Task<NotificationOperation> MarkReadAsync(int restaurantId, int userId, long notificationId)
    {
        if (notificationId <= 0) return NotificationOperation.Invalid;
        if (!await repository.ExistsAsync(restaurantId, notificationId)) return NotificationOperation.NotFound;
        var inserted = await repository.MarkReadAsync(userId, restaurantId, notificationId);
        return inserted > 0 ? NotificationOperation.MarkedRead : NotificationOperation.AlreadyRead;
    }

    public Task MarkAllReadAsync(int restaurantId, int userId) => repository.MarkAllReadAsync(restaurantId, userId);
}
