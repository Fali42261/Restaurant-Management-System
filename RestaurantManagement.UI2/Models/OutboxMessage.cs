using SQLite;
namespace RestaurantManagement.UI2.Models;
[Table("OutboxMessages")]
public sealed class OutboxMessage
{
    [PrimaryKey] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Indexed] public string OwnerId { get; set; } = string.Empty;
    [Indexed] public string AggregateType { get; set; } = string.Empty;
    [Indexed] public string AggregateId { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    [Indexed] public string Status { get; set; } = "Pending";
    public int RetryCount { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastAttemptUtc { get; set; }
    public string? LastError { get; set; }
}