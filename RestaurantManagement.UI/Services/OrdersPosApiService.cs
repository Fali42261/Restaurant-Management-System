using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Maui.Storage;
using RestaurantManagement.UI.Configuration;
using RestaurantManagement.UI.Models;

namespace RestaurantManagement.UI.Services;

/// <summary>
/// Restaurant-scoped Orders and POS API client. The active restaurant is carried by
/// the access token selected during sign-in; never send a client-supplied RestaurantId.
/// </summary>
public sealed class OrdersPosApiService
{
    private static readonly HttpClient Client = new()
    {
        BaseAddress = new Uri(AppConfig.Api.BaseUrl, UriKind.Absolute),
        Timeout = TimeSpan.FromSeconds(AppConfig.Application.RequestTimeoutSeconds)
    };
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public Task<PagedResult<ReservationDto>?> GetReservationsAsync(DateTime? date = null, string? status = null, CancellationToken ct = default)
    {
        var query = "api/v1/reservations?pageNumber=1&pageSize=100";
        if (date.HasValue) query += "&date=" + Uri.EscapeDataString(date.Value.ToString("yyyy-MM-dd"));
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All statuses", StringComparison.OrdinalIgnoreCase))
            query += "&status=" + Uri.EscapeDataString(status);
        return SendAsync<PagedResult<ReservationDto>>(HttpMethod.Get, query, null, ct);
    }

    public Task<object?> CreateReservationAsync(ReservationRequest request, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/v1/reservations", request, ct);

    public Task<object?> UpdateReservationAsync(int reservationId, ReservationRequest request, CancellationToken ct = default)
    {
        if (reservationId <= 0) throw new ArgumentException("A valid reservation is required.", nameof(reservationId));
        return SendAsync<object>(HttpMethod.Put, $"api/v1/reservations/{reservationId}", request, ct);
    }

    public Task UpdateReservationStatusAsync(int reservationId, string status, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Put, $"api/v1/reservations/{reservationId}/status", new { Status = status }, ct);

    public Task DeleteReservationAsync(int reservationId, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Delete, $"api/v1/reservations/{reservationId}", null, ct);

    public Task<PagedResult<ProductDto>?> GetProductsAsync(CancellationToken ct = default) =>
        SendAsync<PagedResult<ProductDto>>(HttpMethod.Get, AppConfig.Routes.Products, null, ct);

    // One shared request entry point for Menu Management CRUD; all calls still use the
    // same authenticated envelope/error handling pipeline below.
    public Task<T?> SendMenuRequestAsync<T>(HttpMethod method, string route, object? payload = null, CancellationToken ct = default) =>
        SendAsync<T>(method, route, payload, ct);

    public Task<PagedResult<OrderDto>?> GetOrdersAsync(CancellationToken ct = default) =>
        SendAsync<PagedResult<OrderDto>>(HttpMethod.Get, AppConfig.Routes.Orders, null, ct);

    public Task<PagedResult<KitchenTicketDto>?> GetKitchenTicketsAsync(int pageNumber = 1, int pageSize = 100, CancellationToken ct = default) =>
        SendAsync<PagedResult<KitchenTicketDto>>(HttpMethod.Get,
            AppConfig.Routes.KitchenTickets + $"?pageNumber={Math.Max(1, pageNumber)}&pageSize={Math.Clamp(pageSize, 1, 100)}", null, ct);

    public Task UpdateKitchenTicketStatusAsync(int ticketId, string status, CancellationToken ct = default)
    {
        if (ticketId <= 0) throw new ArgumentException("A valid kitchen ticket is required.", nameof(ticketId));
        if (string.IsNullOrWhiteSpace(status)) throw new ArgumentException("A kitchen ticket status is required.", nameof(status));
        return SendAsync<object>(HttpMethod.Put, string.Format(AppConfig.Routes.UpdateKotStatus, ticketId), new { Status = status }, ct);
    }

    public Task<PagedResult<BillDto>?> GetBillsAsync(CancellationToken ct = default) =>
        SendAsync<PagedResult<BillDto>>(HttpMethod.Get, AppConfig.Routes.Bills, null, ct);

    public Task<List<FloorApiModel>?> GetFloorsAsync(CancellationToken ct = default) =>
        SendAsync<List<FloorApiModel>>(HttpMethod.Get, AppConfig.Routes.Floors, null, ct);

    public Task<List<TableDto>?> GetTablesAsync(CancellationToken ct = default) =>
        SendAsync<List<TableDto>>(HttpMethod.Get, AppConfig.Routes.Tables, null, ct);

    public Task<CheckoutResult?> CheckoutAsync(PosCheckoutRequest request, CancellationToken ct = default) =>
        SendAsync<CheckoutResult>(HttpMethod.Post, AppConfig.Routes.PosCheckout, request, ct);

    public Task<CheckoutResult?> CreateTableOrderAsync(int tableId, List<PosCheckoutItem> items, CancellationToken ct = default) =>
        CheckoutAsync(new PosCheckoutRequest("Walk-in Guest", "DineIn", tableId, 0m, 0m, "Unpaid", 0m, items, 0m, false), ct);

    public Task<GeneratedInvoiceDto?> CreateInvoiceForOrderAsync(int orderId, CancellationToken ct = default) =>
        SendAsync<GeneratedInvoiceDto>(HttpMethod.Post, $"api/v1/orders/{orderId}/bill", null, ct);

    public Task<object?> CreateBillAsync(CreateBillApiRequest request, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, AppConfig.Routes.CreateBill, request, ct);

    public Task ReplaceOrderItemsAsync(int orderId, List<ReplaceOrderItem> items, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Put, string.Format(AppConfig.Routes.ReplaceOrderItems, orderId), new { Items = items }, ct);

    public async Task MarkBillPaidAsync(int billId, CancellationToken ct = default)
    {
        if (billId == 0) throw new ArgumentException("A valid bill is required.", nameof(billId));
        await SendAsync<object>(HttpMethod.Put, string.Format(AppConfig.Routes.PayBill, billId), null, ct);
    }

    public async Task DeleteOrderAsync(int orderId, CancellationToken ct = default)
    {
        if (orderId == 0) throw new ArgumentException("A valid order is required.", nameof(orderId));
        await SendAsync<object>(HttpMethod.Delete, string.Format(AppConfig.Routes.DeleteOrder, orderId), null, ct);
    }

    private static async Task<T?> SendAsync<T>(HttpMethod method, string route, object? payload, CancellationToken ct)
    {
        var token = await SecureStorage.Default.GetAsync("swapDigit.accessToken");
        if (string.IsNullOrWhiteSpace(token))
            throw new OrdersPosApiException("Please sign in again.", HttpStatusCode.Unauthorized);

        using var request = new HttpRequestMessage(method, route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (payload is not null) request.Content = JsonContent.Create(payload, options: JsonOptions);

        using var response = await Client.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        ApiEnvelope<T>? envelope = null;
        if (!string.IsNullOrWhiteSpace(body))
        {
            try { envelope = JsonSerializer.Deserialize<ApiEnvelope<T>>(body, JsonOptions); }
            catch (JsonException) { }
        }

        if (!response.IsSuccessStatusCode || envelope?.Success != true)
            throw new OrdersPosApiException(
                envelope?.Message ?? $"Orders/POS API request failed ({(int)response.StatusCode}).",
                response.StatusCode);
        return envelope.Data;
    }

    private sealed class ApiEnvelope<T>
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }
    }
}

public sealed class OrdersPosApiException(string message, HttpStatusCode statusCode) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public sealed class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public bool HasMore { get; set; }
}

public sealed class ProductDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string? CategoryName { get; set; }
    public string? Category { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsVeg { get; set; } = true;
    public string? ImageUrl { get; set; }
    public string? Unit { get; set; }
}

public sealed class CategoryDto
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class OrderDto
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string? CustomerName { get; set; }
    public string OrderType { get; set; } = "";
    public int? TableId { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = "";
    public string ItemSummary { get; set; } = "";
    public int Quantity { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class KitchenTicketDto
{
    public int TicketId { get; set; }
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string TicketNumber { get; set; } = "";
    public string OrderType { get; set; } = "";
    public int? TableId { get; set; }
    public string Location { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string Items { get; set; } = "";
}

public sealed class BillDto
{
    public int BillId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public int? OrderId { get; set; }
    public string CustomerName { get; set; } = "";
    public string OrderType { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string PaymentMethod { get; set; } = "";
    public decimal CashReceived { get; set; }
    public decimal ChangeAmount { get; set; }
    public decimal AmountPaid { get; set; }
    public string Status { get; set; } = "";
    public string ItemSummary { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class TableDto
{
    public int TableId { get; set; }
    public string Name { get; set; } = "";
    public int Seats { get; set; }
    public string Status { get; set; } = "";
    public int FloorId { get; set; }
    public string FloorName { get; set; } = "";
    public string DisplayName => string.IsNullOrWhiteSpace(FloorName)
        ? $"{Name} ({Seats} seats)"
        : $"{FloorName} • {Name} ({Seats} seats)";
}

public sealed class TableOrderResult
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public decimal Total { get; set; }
    public string Status { get; set; } = "";
}

public sealed class GeneratedInvoiceDto
{
    public int BillId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
}

public sealed class CheckoutResult
{
    public int OrderId { get; set; }
    public int TicketId { get; set; }
    public int? BillId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string? InvoiceNumber { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public decimal AmountPaid { get; set; }
    public string PaymentStatus { get; set; } = "";
    public string KotStatus { get; set; } = "";
    public string Status { get; set; } = "";
}


public sealed class ReservationRequest
{
    public string GuestName { get; set; } = "";
    public string MobileNumber { get; set; } = "";
    public DateTime ReservationDate { get; set; }
    public TimeSpan ReservationTime { get; set; }
    public int GuestCount { get; set; }
    public int? TableId { get; set; }
    public string? Notes { get; set; }
}

public sealed class ReservationDto
{
    public int ReservationId { get; set; }
    public string GuestName { get; set; } = "";
    public string MobileNumber { get; set; } = "";
    public DateTime ReservationDate { get; set; }
    public TimeSpan ReservationTime { get; set; }
    public int GuestCount { get; set; }
    public int? TableId { get; set; }
    public string? TableName { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Notes { get; set; }
}
