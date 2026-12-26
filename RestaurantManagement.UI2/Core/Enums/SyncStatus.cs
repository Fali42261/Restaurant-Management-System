namespace RestaurantManagement.UI2.Core.Enums;

public enum SyncStatus
{
    LocalOnly = 1,
    Pending = 2,
    Syncing = 3,
    Synced = 4,
    Conflict = 5,
    Failed = 6
}
