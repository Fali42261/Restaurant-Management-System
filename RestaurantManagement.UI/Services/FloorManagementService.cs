using RestaurantManagement.UI.Models;

namespace RestaurantManagement.UI.Services;

/// <summary>
/// Feature service for Floor & Management. Keeps floor/table API access out of page code-behind.
/// </summary>
public sealed class FloorManagementService
{
    private readonly OrdersPosApiService _api = new();

    public async Task<FloorManagementSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var floorsTask = _api.GetFloorsAsync(cancellationToken);
        var tablesTask = _api.GetTablesAsync(cancellationToken);
        await Task.WhenAll(floorsTask, tablesTask);

        var floors = await floorsTask
            ?? throw new InvalidOperationException("Floors API returned no data.");
        var tables = await tablesTask
            ?? throw new InvalidOperationException("Tables API returned no data.");

        return new FloorManagementSnapshot(floors, tables);
    }

    public Task DeleteFloorAsync(int floorId, CancellationToken cancellationToken = default)
    {
        if (floorId <= 0) throw new ArgumentOutOfRangeException(nameof(floorId));
        return _api.SendMenuRequestAsync<object>(HttpMethod.Delete, $"api/v1/floors/{floorId}", ct: cancellationToken);
    }

    public Task DeleteTableAsync(int tableId, CancellationToken cancellationToken = default)
    {
        if (tableId <= 0) throw new ArgumentOutOfRangeException(nameof(tableId));
        return _api.SendMenuRequestAsync<object>(HttpMethod.Delete, $"api/v1/tables/{tableId}", ct: cancellationToken);
    }
}

public sealed record FloorManagementSnapshot(
    IReadOnlyList<FloorApiModel> Floors,
    IReadOnlyList<TableDto> Tables);
