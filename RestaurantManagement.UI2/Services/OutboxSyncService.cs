using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using RestaurantManagement.UI2.Core;
using RestaurantManagement.UI2.Models;

namespace RestaurantManagement.UI2.Services;

public sealed class OutboxSyncService(HttpClient httpClient, IOfflineQueue queue, ILocalDatabase queueDatabase, IAuthenticationService authenticationService) : IOutboxSyncService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    public async Task SyncPendingAsync(CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet) return;
        if (!await _syncLock.WaitAsync(0, cancellationToken)) return;

        List<OutboxMessage> pending = [];
        try
        {
            var token = await authenticationService.GetTokenAsync();
            if (string.IsNullOrWhiteSpace(token)) return;
            var ownerId = await SecureStorage.Default.GetAsync(ApiClientConfiguration.OwnerIdStorageKey);
            if (string.IsNullOrWhiteSpace(ownerId)) return;

            var deviceId = Preferences.Default.Get(ApiClientConfiguration.DeviceIdStorageKey, string.Empty);
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                deviceId = Guid.NewGuid().ToString("N");
                Preferences.Default.Set(ApiClientConfiguration.DeviceIdStorageKey, deviceId);
            }

            var candidates = await queue.GetPendingAsync(ownerId, 500, cancellationToken);
            var now = DateTime.UtcNow;
            pending = candidates.Where(item => item.LastAttemptUtc is null ||
                    now - item.LastAttemptUtc.Value >= TimeSpan.FromSeconds(Math.Min(300, Math.Pow(2, Math.Clamp(item.RetryCount, 0, 8)))))
                .Take(ApiClientConfiguration.SyncBatchSize).ToList();
            if (pending.Count == 0)
            {
                await PullChangesAsync(token, cancellationToken);
                return;
            }

            foreach (var item in pending)
            {
                item.Status = "Syncing";
                item.LastAttemptUtc = now;
                item.LastError = null;
                await queue.UpdateAsync(item, cancellationToken);
            }

            var operations = pending.Select(item => new
            {
                operationId = Guid.Parse(item.Id),
                deviceId,
                entityType = item.AggregateType,
                entityId = item.AggregateId,
                operation = item.Operation,
                payload = JsonSerializer.Deserialize<JsonElement>(item.PayloadJson),
                occurredAtUtc = new DateTimeOffset(DateTime.SpecifyKind(item.CreatedUtc, DateTimeKind.Utc))
            }).ToArray();

            using var request = new HttpRequestMessage(HttpMethod.Post, ApiClientConfiguration.Routes.SyncPush)
            {
                Content = JsonContent.Create(new { operations }, options: JsonOptions)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<SyncPushResponse>(JsonOptions, cancellationToken);
            if (result is null) throw new InvalidOperationException("The sync API returned an empty response.");

            var statuses = result.Results.ToDictionary(x => x.OperationId, x => x.Status);
            foreach (var item in pending)
            {
                if (!Guid.TryParse(item.Id, out var operationId) || !statuses.TryGetValue(operationId, out var status))
                {
                    item.Status = "Failed";
                    item.RetryCount++;
                    item.LastError = "The server response did not include this operation. It will be retried safely.";
                    await queue.UpdateAsync(item, cancellationToken);
                    continue;
                }

                item.LastAttemptUtc = DateTime.UtcNow;
                if (status is "accepted" or "already-processed")
                {
                    item.Status = "Synced";
                    item.LastError = null;
                    if (item.AggregateType == "PosOrder")
                        await queueDatabase.MarkOrderSyncedAsync(item.AggregateId, ownerId, cancellationToken);
                }
                else
                {
                    item.Status = "Failed";
                    item.RetryCount++;
                    item.LastError = $"Sync returned status: {status}";
                }
                await queue.UpdateAsync(item, cancellationToken);
            }
            await PullChangesAsync(token, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            // Only mark the exact batch that was sent; leave unrelated queued records untouched.
            foreach (var item in pending.Where(x => x.Status != "Synced"))
            {
                item.RetryCount++;
                item.LastAttemptUtc = DateTime.UtcNow;
                item.Status = "Failed";
                item.LastError = exception is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized }
                    ? "Authentication expired. Sign in again; this operation remains safely retryable."
                    : exception.Message;
                await queue.UpdateAsync(item, CancellationToken.None);
            }
        }
        finally
        {
            _syncLock.Release();
        }
    }


    private async Task PullChangesAsync(string token, CancellationToken cancellationToken)
    {
        var ownerId = await SecureStorage.Default.GetAsync(ApiClientConfiguration.OwnerIdStorageKey);
        if (string.IsNullOrWhiteSpace(ownerId)) return;
        var cursorKey = $"{ApiClientConfiguration.SyncPullCursorStorageKey}_{ownerId}";
        var cursor = Preferences.Default.Get(cursorKey, 0L);
        while (true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"{ApiClientConfiguration.Routes.SyncPull}?cursor={cursor}&take=100");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var page = await response.Content.ReadFromJsonAsync<SyncPullResponse>(JsonOptions, cancellationToken);
            if (page is null) throw new InvalidOperationException("The sync pull API returned an empty response.");

            foreach (var change in page.Changes)
            {
                if (change.EntityType == "PosKotTicket" && change.Operation == "UpdateStatus" &&
                    change.Payload.ValueKind == JsonValueKind.Object)
                {
                    var kotId = change.Payload.TryGetProperty("kotId", out var kotIdElement) ? kotIdElement.GetString() : null;
                    var status = change.Payload.TryGetProperty("status", out var statusElement) ? statusElement.GetString() : null;
                    var updated = change.Payload.TryGetProperty("updatedAtUtc", out var updatedElement) && updatedElement.TryGetDateTime(out var updatedAtUtc)
                        ? updatedAtUtc : DateTime.MinValue;
                    if (!string.IsNullOrWhiteSpace(kotId) && !string.IsNullOrWhiteSpace(status) && updated != DateTime.MinValue)
                        await queueDatabase.ApplyRemoteKotStatusAsync(kotId, status, updated, ownerId, cancellationToken);
                    continue;
                }
                if (change.EntityType != "PosOrder" || change.Operation != "CreateOrder" ||
                    change.Payload.ValueKind != JsonValueKind.Object) continue;
                if (!change.Payload.TryGetProperty("order", out var orderElement) ||
                    !change.Payload.TryGetProperty("bill", out var billElement) ||
                    !change.Payload.TryGetProperty("items", out var itemsElement) ||
                    !change.Payload.TryGetProperty("kot", out var kotElement)) continue;

                var order = JsonSerializer.Deserialize<PosOrder>(orderElement.GetRawText(), JsonOptions);
                var bill = JsonSerializer.Deserialize<PosBill>(billElement.GetRawText(), JsonOptions);
                var items = JsonSerializer.Deserialize<List<PosOrderItem>>(itemsElement.GetRawText(), JsonOptions);
                var kot = JsonSerializer.Deserialize<PosKotTicket>(kotElement.GetRawText(), JsonOptions);
                PosPayment? payment = null;
                if (change.Payload.TryGetProperty("payment", out var paymentElement) &&
                    paymentElement.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))
                    payment = JsonSerializer.Deserialize<PosPayment>(paymentElement.GetRawText(), JsonOptions);
                if (order is not null && bill is not null && items is not null && kot is not null)
                    await queueDatabase.ApplyRemoteOrderAsync(order, items, bill, payment, kot, ownerId, cancellationToken);
            }

            cursor = page.NextCursor;
            Preferences.Default.Set(cursorKey, cursor);
            if (!page.HasMore || page.Changes.Count == 0) break;
        }
    }

    private sealed record SyncPullResponse(IReadOnlyList<SyncPullChange> Changes, long NextCursor, bool HasMore);
    private sealed record SyncPullChange(long Cursor, Guid OperationId, string DeviceId, string EntityType, string EntityId, string Operation, JsonElement Payload, DateTimeOffset OccurredAtUtc);
    private sealed record SyncPushResponse(int Received, int Accepted, int AlreadyProcessed,
        IReadOnlyList<SyncOperationResult> Results, DateTimeOffset ProcessedAtUtc);
    private sealed record SyncOperationResult(Guid OperationId, string Status);
}
