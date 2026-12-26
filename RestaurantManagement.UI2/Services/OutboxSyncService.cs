using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using RestaurantManagement.UI2.Core;
using RestaurantManagement.UI2.Models;

namespace RestaurantManagement.UI2.Services;

public sealed class OutboxSyncService(HttpClient httpClient, IOfflineQueue queue) : IOutboxSyncService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    public async Task SyncPendingAsync(CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet) return;
        if (!await _syncLock.WaitAsync(0, cancellationToken)) return;

        try
        {
            var token = await SecureStorage.Default.GetAsync(ApiClientConfiguration.AccessTokenStorageKey);
            if (string.IsNullOrWhiteSpace(token)) return;

            var deviceId = Preferences.Default.Get(ApiClientConfiguration.DeviceIdStorageKey, string.Empty);
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                deviceId = Guid.NewGuid().ToString("N");
                Preferences.Default.Set(ApiClientConfiguration.DeviceIdStorageKey, deviceId);
            }

            var candidates = await queue.GetPendingAsync(500, cancellationToken);
            var now = DateTime.UtcNow;
            var pending = candidates.Where(item => item.LastAttemptUtc is null ||
                    now - item.LastAttemptUtc.Value >= TimeSpan.FromSeconds(Math.Min(300, Math.Pow(2, Math.Clamp(item.RetryCount, 0, 8)))))
                .Take(ApiClientConfiguration.SyncBatchSize).ToList();
            if (pending.Count == 0) return;

            var operations = pending.Select(item => new
            {
                operationId = Guid.Parse(item.Id),
                deviceId,
                entityType = item.AggregateType,
                entityId = item.AggregateId,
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
                    continue;

                item.LastAttemptUtc = DateTime.UtcNow;
                if (status is "accepted" or "already-processed")
                {
                    item.Status = "Synced";
                    item.LastError = null;
                }
                else
                {
                    item.Status = "Failed";
                    item.RetryCount++;
                    item.LastError = $"Sync returned status: {status}";
                }
                await queue.UpdateAsync(item, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Keep the outbox durable. A later reconnect or app launch retries the same OperationId.
            var pending = await queue.GetPendingAsync(ApiClientConfiguration.SyncBatchSize, CancellationToken.None);
            foreach (var item in pending)
            {
                item.RetryCount++;
                item.LastAttemptUtc = DateTime.UtcNow;
                item.Status = "Failed";
                item.LastError = exception.Message;
                await queue.UpdateAsync(item, CancellationToken.None);
            }
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private sealed record SyncPushResponse(int Received, int Accepted, int AlreadyProcessed,
        IReadOnlyList<SyncOperationResult> Results, DateTimeOffset ProcessedAtUtc);
    private sealed record SyncOperationResult(Guid OperationId, string Status);
}