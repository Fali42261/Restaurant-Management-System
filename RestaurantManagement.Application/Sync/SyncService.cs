using System.Text.Json;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Application.Configuration;

namespace SwapDigit.Application.Sync;

public sealed class SyncService(IUnitOfWork unitOfWork, ISyncRepository repository) : ISyncService
{
    public async Task<SyncPushResponse> PushAsync(SyncPushRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (ownerId == Guid.Empty) throw new ArgumentException("A valid authenticated owner is required.", nameof(ownerId));
        if (request.Operations is null || request.Operations.Count < 1 || request.Operations.Count > ApiConfiguration.Defaults.MaximumSyncBatchSize)
            throw new ArgumentException($"A sync batch must contain between 1 and {ApiConfiguration.Defaults.MaximumSyncBatchSize} operations.", nameof(request));

        Validate(request.Operations);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var results = new List<SyncOperationResult>(request.Operations.Count);
            var accepted = 0;
            var duplicates = 0;

            foreach (var operation in request.Operations)
            {
                var isNew = await repository.StoreIfNewAsync(operation, ownerId, cancellationToken);
                if (isNew && operation.EntityType == "PosOrder" && operation.Operation == "CreateOrder")
                    await repository.ApplyPosOrderAsync(operation, ownerId, cancellationToken);
                if (isNew && operation.EntityType == "PosKotTicket" && operation.Operation == "UpdateStatus")
                    await repository.ApplyKotStatusAsync(operation, ownerId, cancellationToken);
                if (isNew)
                {
                    accepted++;
                    results.Add(new SyncOperationResult(operation.OperationId, "accepted"));
                }
                else
                {
                    duplicates++;
                    results.Add(new SyncOperationResult(operation.OperationId, "already-processed"));
                }
            }

            await unitOfWork.CommitAsync(cancellationToken);
            return new SyncPushResponse(request.Operations.Count, accepted, duplicates, results, DateTimeOffset.UtcNow);
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }


    public async Task<SyncPullResponse> PullAsync(Guid ownerId, long afterCursor, int take, CancellationToken cancellationToken)
    {
        if (ownerId == Guid.Empty || afterCursor < 0) throw new ArgumentException("Invalid sync cursor or owner.");
        await unitOfWork.OpenAsync(cancellationToken);
        var size = Math.Clamp(take, 1, 200);
        var changes = await repository.GetChangesAsync(ownerId, afterCursor, size + 1, cancellationToken);
        var hasMore = changes.Count > size;
        var page = changes.Take(size).ToArray();
        return new SyncPullResponse(page, page.Length == 0 ? afterCursor : page[^1].Cursor, hasMore);
    }

    private static void Validate(IReadOnlyList<SyncOperation> operations)
    {
        if (operations.Any(x => x.OperationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(x.DeviceId) || x.DeviceId.Length > 100 ||
            string.IsNullOrWhiteSpace(x.EntityType) || x.EntityType.Length > 100 ||
            string.IsNullOrWhiteSpace(x.EntityId) || x.EntityId.Length > 100 ||
            string.IsNullOrWhiteSpace(x.Operation) || x.Operation.Length > 50 ||
            x.Payload.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null))
            throw new ArgumentException("Every operation requires an id, device, entity type, entity id, operation name and JSON payload.");

        if (operations.Select(x => x.OperationId).Distinct().Count() != operations.Count)
            throw new ArgumentException("A batch cannot contain duplicate operation IDs.");


        foreach (var operation in operations.Where(x => x.EntityType == "PosKotTicket" && x.Operation == "UpdateStatus"))
        {
            if (operation.Payload.ValueKind != JsonValueKind.Object ||
                !operation.Payload.TryGetProperty("kotId", out var kotId) || string.IsNullOrWhiteSpace(kotId.GetString()) ||
                !operation.Payload.TryGetProperty("previousStatus", out var previousStatus) ||
                previousStatus.GetString() is not ("Pending" or "Preparing" or "Ready" or "Served") ||
                !operation.Payload.TryGetProperty("status", out var status) ||
                status.GetString() is not ("Pending" or "Preparing" or "Ready" or "Served") ||
                !operation.Payload.TryGetProperty("updatedAtUtc", out var updated) || !updated.TryGetDateTime(out _))
                throw new ArgumentException("A KOT status operation contains invalid fields.");
            var previousValue = operation.Payload.GetProperty("previousStatus").GetString();
            var nextValue = operation.Payload.GetProperty("status").GetString();
            var validTransition = (previousValue, nextValue) is ("Pending", "Preparing") or ("Preparing", "Ready") or ("Preparing", "Pending") or ("Ready", "Served");
            if (!validTransition) throw new ArgumentException("The requested KOT status transition is not allowed.");
        }

        foreach (var operation in operations.Where(x => x.EntityType == "PosOrder" && x.Operation == "CreateOrder"))
        {
            if (operation.Payload.ValueKind != JsonValueKind.Object ||
                !operation.Payload.TryGetProperty("order", out var order) ||
                !operation.Payload.TryGetProperty("items", out var items) ||
                items.ValueKind != JsonValueKind.Array || items.GetArrayLength() == 0)
                throw new ArgumentException("A POS order must contain an order object and at least one item.");
            if (!order.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(id.GetString()) || id.GetString()!.Length > 32 ||
                !order.TryGetProperty("orderNumber", out var number) || string.IsNullOrWhiteSpace(number.GetString()) ||
                !order.TryGetProperty("orderType", out var orderType) ||
                orderType.GetString() is not ("DineIn" or "Takeaway" or "Delivery" or "Online") ||
                !order.TryGetProperty("subtotalMinor", out var subtotal) || !subtotal.TryGetInt64(out var subtotalMinor) || subtotalMinor < 0 ||
                !order.TryGetProperty("taxMinor", out var tax) || !tax.TryGetInt64(out var taxMinor) || taxMinor < 0 ||
                !order.TryGetProperty("discountMinor", out var discount) || !discount.TryGetInt64(out var discountMinor) || discountMinor < 0 ||
                !order.TryGetProperty("totalMinor", out var total) || !total.TryGetInt64(out var totalMinor) ||
                discountMinor > subtotalMinor || totalMinor != subtotalMinor - discountMinor + taxMinor)
                throw new ArgumentException("The POS order header contains invalid identifiers, type or totals.");
            if (!operation.Payload.TryGetProperty("bill", out var bill) ||
                !bill.TryGetProperty("id", out var billId) || string.IsNullOrWhiteSpace(billId.GetString()) || billId.GetString()!.Length > 32 ||
                !bill.TryGetProperty("billNumber", out var billNumber) || string.IsNullOrWhiteSpace(billNumber.GetString()) ||
                !bill.TryGetProperty("subtotalMinor", out var billSubtotal) || !billSubtotal.TryGetInt64(out var billSubtotalMinor) || billSubtotalMinor != subtotalMinor ||
                !bill.TryGetProperty("taxMinor", out var billTax) || !billTax.TryGetInt64(out var billTaxMinor) || billTaxMinor != taxMinor ||
                !bill.TryGetProperty("discountMinor", out var billDiscount) || !billDiscount.TryGetInt64(out var billDiscountMinor) || billDiscountMinor != discountMinor ||
                !bill.TryGetProperty("totalMinor", out var billTotal) || !billTotal.TryGetInt64(out var billTotalMinor) || billTotalMinor != totalMinor)
                throw new ArgumentException("A POS order must include a bill whose amounts match the order.");
            if (!operation.Payload.TryGetProperty("kot", out var kot) ||
                !kot.TryGetProperty("id", out var kotId) || string.IsNullOrWhiteSpace(kotId.GetString()) ||
                !kot.TryGetProperty("ticketNumber", out var ticketNumber) || string.IsNullOrWhiteSpace(ticketNumber.GetString()) ||
                !kot.TryGetProperty("updatedUtc", out var kotUpdated) || !kotUpdated.TryGetDateTime(out _))
                throw new ArgumentException("A POS order must include a valid kitchen ticket.");
            foreach (var item in items.EnumerateArray())
            {
                if (!item.TryGetProperty("id", out var itemId) || string.IsNullOrWhiteSpace(itemId.GetString()) ||
                    !item.TryGetProperty("quantity", out var quantity) || !quantity.TryGetInt32(out var count) || count < 1 ||
                    !item.TryGetProperty("unitPriceMinor", out var unitPrice) || !unitPrice.TryGetInt64(out var unitAmount) || unitAmount < 0 ||
                    !item.TryGetProperty("lineTotalMinor", out var lineTotal) || !lineTotal.TryGetInt64(out var lineAmount) || lineAmount != unitAmount * count ||
                    !item.TryGetProperty("foodType", out var foodType) || foodType.GetString() is not ("Veg" or "Non-Veg") ||
                    !item.TryGetProperty("name", out var itemName) || string.IsNullOrWhiteSpace(itemName.GetString()))
                    throw new ArgumentException("A POS order line contains invalid identifiers, food type, quantity or amounts.");
            }
        }
    }
}

public interface ISyncService
{
    Task<SyncPushResponse> PushAsync(SyncPushRequest request, Guid ownerId, CancellationToken cancellationToken);
    Task<SyncPullResponse> PullAsync(Guid ownerId, long afterCursor, int take, CancellationToken cancellationToken);
}
