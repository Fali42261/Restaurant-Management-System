using System.Net;
using RestaurantManagement.UI.Configuration;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.Models.Responses;
using RestaurantManagement.UI.Services.Api;

namespace RestaurantManagement.UI.Services;

public sealed class InventoryApiService
{
    private readonly ApiClient _api = new();

    public async Task<List<InventoryItemDto>> GetItemsAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var route = AppConfig.Routes.InventoryItems;
        if (!string.IsNullOrWhiteSpace(search))
            route += $"&search={Uri.EscapeDataString(search.Trim())}";
        var result = await _api.GetAsync<InventoryItemsPage>(route, authorized: true, cancellationToken: cancellationToken);
        return result?.Items ?? [];
    }

    public async Task<Guid> CreateItemAsync(string name, string unit, decimal openingStock, decimal reorderLevel, decimal costPrice, CancellationToken cancellationToken = default)
    {
        var result = await _api.PostAsync<CreatedInventoryItemDto>(AppConfig.Routes.InventoryItems,
            new { Name = name, Unit = unit, OpeningStock = openingStock, ReorderLevel = reorderLevel, CostPrice = costPrice },
            authorized: true, cancellationToken: cancellationToken);
        return result?.ItemId is { } id && id != Guid.Empty
            ? id
            : throw new ApiException("The API did not return the created inventory item ID.", HttpStatusCode.BadGateway);
    }

    public async Task UpdateItemAsync(InventoryItemDto item, string name, string unit, decimal reorderLevel, decimal costPrice, CancellationToken cancellationToken = default)
    {
        await _api.PutAsync<object>(string.Format(AppConfig.Routes.InventoryItemById, item.ItemId),
            new { Name = name, Unit = unit, ReorderLevel = reorderLevel, CostPrice = costPrice, IsActive = item.IsActive },
            authorized: true, cancellationToken: cancellationToken);
    }

    public async Task ArchiveItemAsync(Guid itemId, CancellationToken cancellationToken = default) =>
        await _api.DeleteAsync<object>(string.Format(AppConfig.Routes.InventoryItemById, itemId), authorized: true, cancellationToken: cancellationToken);

    public async Task RecordMovementAsync(Guid itemId, string type, decimal quantity, string? reference, string? notes, CancellationToken cancellationToken = default)
    {
        await _api.PostAsync<object>(AppConfig.Routes.InventoryMovements,
            new { ItemId = itemId, MovementType = type, Quantity = quantity, Reference = reference, Notes = notes },
            authorized: true, cancellationToken: cancellationToken);
    }

    public async Task<List<StockMovementDto>> GetMovementsAsync(Guid? itemId = null, CancellationToken cancellationToken = default)
    {
        var route = AppConfig.Routes.InventoryMovementsList;
        if (itemId.HasValue)
            route += $"&itemId={itemId.Value:D}";
        var result = await _api.GetAsync<InventoryMovementsPage>(route, authorized: true, cancellationToken: cancellationToken);
        return result?.Items ?? [];
    }
}
