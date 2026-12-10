using System.Text.Json.Serialization;

namespace RestaurantManagement.UI.Models;

public sealed class NotificationListResponse
{
    [JsonPropertyName("items")]
    public List<NotificationItem> Items { get; set; } = [];
    [JsonPropertyName("unreadCount")]
    public int UnreadCount { get; set; }
}

public sealed class NotificationItem
{
    public long NotificationId { get; set; }
    public string NotificationType { get; set; } = "";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityId { get; set; }
    public DateTime CreatedDate { get; set; }
    public bool IsRead { get; set; }
    public string TimeText => CreatedDate.ToLocalTime().ToString("dd MMM, hh:mm tt");
}
