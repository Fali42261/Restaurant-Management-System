namespace RestaurantManagement.API.Models;

public sealed record CategoryRequest(string Name, int SortOrder = 0, bool IsActive = true);

public sealed record ProductAvailabilityRequest(bool IsAvailable);
