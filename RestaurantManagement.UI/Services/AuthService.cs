using System.Net;
using Microsoft.Maui.Storage;
using RestaurantManagement.UI.Configuration;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.Services.Interfaces;
using RestaurantManagement.UI.Services.Api;
using RestaurantManagement.UI.Models.Responses;

namespace RestaurantManagement.UI.Services;

public sealed class AuthService : IAuthService
{
    private static readonly ApiClient Api = new();

    public async Task<string> RegisterOwnerAsync(OwnerRegistrationRequest request, CancellationToken cancellationToken = default)
    {
        var response = await Api.PostResponseAsync<OwnerRegistrationResponse>(
            AppConfig.Routes.Register, request, cancellationToken: cancellationToken);
        if (response.Data is null || response.Data.UserId <= 0 ||
            !string.Equals(response.Data.Role, "Owner", StringComparison.OrdinalIgnoreCase))
            throw new ApiException("The API did not return a valid owner account response.", HttpStatusCode.BadGateway);
        return string.IsNullOrWhiteSpace(response.Message) ? "Owner account created successfully." : response.Message;
    }

    public Task<string> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        Api.PostMessageAsync(AppConfig.Routes.ForgotPassword, request, cancellationToken: cancellationToken);

    public Task<string> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        Api.PostMessageAsync(AppConfig.Routes.ResetPassword, request, cancellationToken: cancellationToken);

    public async Task<string> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var message = await Api.PostMessageAsync(AppConfig.Routes.ChangePassword, request, authorized: true, cancellationToken: cancellationToken);
        SecureStorage.Default.Remove(AppConfig.Security.AccessTokenStorageKey);
        SecureStorage.Default.Remove(AppConfig.Security.RefreshTokenStorageKey);
        RestaurantSession.Clear();
        return message;
    }

    public async Task<User> SignInAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var result = await Api.PostAsync<LoginResponse>(AppConfig.Routes.SignIn, request with { EmailOrMobile = request.EmailOrMobile.Trim() }, cancellationToken: cancellationToken);

        if (result is null || string.IsNullOrWhiteSpace(result.AccessToken) ||
            string.IsNullOrWhiteSpace(result.RefreshToken) || result.User is null)
            throw new ApiException("The API returned an incomplete login response. Both access and refresh tokens are required.", HttpStatusCode.BadGateway);

        SecureStorage.Default.Remove(AppConfig.Security.AccessTokenStorageKey);
        SecureStorage.Default.Remove(AppConfig.Security.RefreshTokenStorageKey);
        await SecureStorage.Default.SetAsync(AppConfig.Security.AccessTokenStorageKey, result.AccessToken);
        await SecureStorage.Default.SetAsync(AppConfig.Security.RefreshTokenStorageKey, result.RefreshToken);

        var user = new User
        {
            Id = result.User.UserId,
            FullName = result.User.FullName,
            Email = result.User.Email,
            MobileNumber = result.User.MobileNumber,
            Role = result.User.Role,
            IsActive = true
        };

        // The login response already contains the user's active restaurant memberships.
        // Cache them with the authenticated session so the UI does not make a second,
        // unrelated request before opening the dashboard.
        var restaurants = result.Restaurants ?? [];
        var selectedRestaurant = restaurants.FirstOrDefault();
        RestaurantSession.Set(user, restaurants, selectedRestaurant);
        return user;
    }

    public async Task<List<RestaurantInfo>> GetRestaurantsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var result = await Api.GetAsync<List<RestaurantInfo>>(string.Format(AppConfig.Routes.UserRestaurants, userId), authorized: true, cancellationToken: cancellationToken);
        return result ?? [];
    }

    public async Task<RestaurantInfo> CreateRestaurantAsync(CreateRestaurantInput input, CancellationToken cancellationToken = default)
    {
        var result = await Api.PostAsync<RestaurantInfo>(AppConfig.Routes.CreateRestaurant, input, authorized: true, cancellationToken: cancellationToken);
        return result ?? throw new ApiException("The API did not return the created restaurant.", HttpStatusCode.BadGateway);
    }

    public async Task SelectRestaurantAsync(RestaurantInfo restaurant, CancellationToken cancellationToken = default)
    {
        var result = await Api.PostAsync<RestaurantSelectionResponse>(string.Format(AppConfig.Routes.SelectRestaurant, restaurant.RestaurantId), authorized: true, cancellationToken: cancellationToken);
        if (result is null || string.IsNullOrWhiteSpace(result.AccessToken) || string.IsNullOrWhiteSpace(result.RefreshToken))
            throw new ApiException("The API did not return both restaurant-scoped tokens.", HttpStatusCode.BadGateway);
        await SecureStorage.Default.SetAsync(AppConfig.Security.AccessTokenStorageKey, result.AccessToken);
        await SecureStorage.Default.SetAsync(AppConfig.Security.RefreshTokenStorageKey, result.RefreshToken);
        RestaurantSession.Select(restaurant);
    }

    public async Task<List<DashboardSalesPoint>> GetDashboardSalesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var route = $"{AppConfig.Routes.DashboardSales}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        return await Api.GetAsync<List<DashboardSalesPoint>>(route, authorized: true, cancellationToken: cancellationToken) ?? [];
    }

    public async Task<List<DashboardTopProduct>> GetDashboardTopProductsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var route = $"{AppConfig.Routes.DashboardTopProducts}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        return await Api.GetAsync<List<DashboardTopProduct>>(route, authorized: true, cancellationToken: cancellationToken) ?? [];
    }

    public async Task<ReportsSummary?> GetReportsSummaryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var route = $"{AppConfig.Routes.ReportsSummary}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        return await Api.GetAsync<ReportsSummary>(route, authorized: true, cancellationToken: cancellationToken);
    }

    public async Task<List<ReportPaymentRow>> GetReportPaymentsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var route = $"{AppConfig.Routes.ReportsPayments}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        return await Api.GetAsync<List<ReportPaymentRow>>(route, authorized: true, cancellationToken: cancellationToken) ?? [];
    }

    public async Task<List<ReportOrderStatusRow>> GetReportOrderStatusesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var route = $"{AppConfig.Routes.ReportsOrderStatuses}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        return await Api.GetAsync<List<ReportOrderStatusRow>>(route, authorized: true, cancellationToken: cancellationToken) ?? [];
    }

    public async Task<List<ReportStaffPerformanceRow>> GetReportStaffPerformanceAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var route = $"{AppConfig.Routes.ReportsStaffPerformance}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        return await Api.GetAsync<List<ReportStaffPerformanceRow>>(route, authorized: true, cancellationToken: cancellationToken) ?? [];
    }

    public async Task<List<KitchenTicketApiModel>> GetKitchenTicketsAsync(CancellationToken cancellationToken = default)
    {
        var page = await Api.GetAsync<PagedApiResult<KitchenTicketApiModel>>(AppConfig.Routes.KitchenTickets, authorized: true, cancellationToken: cancellationToken);
        return page?.Items ?? [];
    }

    public async Task UpdateKitchenTicketStatusAsync(int ticketId, string status, CancellationToken cancellationToken = default)
    {
        if (ticketId == 0) throw new ArgumentException("A valid kitchen ticket is required.", nameof(ticketId));
        var allowed = new[] { "New", "Preparing", "Ready", "Served", "Cancelled" };
        if (!allowed.Contains(status, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid kitchen ticket status.", nameof(status));
        await Api.PutAsync<object>(string.Format(AppConfig.Routes.UpdateKotStatus, ticketId),
            new { Status = allowed.First(x => x.Equals(status, StringComparison.OrdinalIgnoreCase)) },
            authorized: true, cancellationToken: cancellationToken);
    }

    public Task<DashboardSummary?> GetDashboardSummaryAsync(CancellationToken cancellationToken = default) =>
        Api.GetAsync<DashboardSummary>(AppConfig.Routes.DashboardSummary, authorized: true, cancellationToken: cancellationToken);

    public async Task<List<FloorApiModel>> GetFloorsAsync(CancellationToken cancellationToken = default) =>
        await Api.GetAsync<List<FloorApiModel>>(AppConfig.Routes.Floors, authorized: true, cancellationToken: cancellationToken) ?? [];

    public async Task<List<TableApiModel>> GetTablesAsync(CancellationToken cancellationToken = default) =>
        await Api.GetAsync<List<TableApiModel>>(AppConfig.Routes.Tables, authorized: true, cancellationToken: cancellationToken) ?? [];

    public async Task<int> CreateFloorAsync(string name, CancellationToken cancellationToken = default)
    {
        var result = await Api.PostAsync<CreatedFloorApiModel>(AppConfig.Routes.CreateFloor,
            new { Name = name }, authorized: true, cancellationToken: cancellationToken);
        return result?.FloorId is { } id && id != 0
            ? id
            : throw new ApiException("The API did not return the created floor ID.", HttpStatusCode.BadGateway);
    }

    public async Task UpdateFloorAsync(int floorId, string name, CancellationToken cancellationToken = default)
    {
        await Api.PutAsync<object>(string.Format(AppConfig.Routes.UpdateFloor, floorId),
            new { Name = name }, authorized: true, cancellationToken: cancellationToken);
    }

    public async Task DeleteFloorAsync(int floorId, CancellationToken cancellationToken = default)
    {
        await Api.DeleteAsync<object>(string.Format(AppConfig.Routes.DeleteFloor, floorId),
            authorized: true, cancellationToken: cancellationToken);
    }

    public async Task<int> CreateTableAsync(string name, int seats, int floorId, CancellationToken cancellationToken = default)
    {
        var result = await Api.PostAsync<CreatedTableApiModel>(AppConfig.Routes.CreateTable,
            new { Name = name, Seats = seats, FloorId = floorId }, authorized: true, cancellationToken: cancellationToken);
        return result?.TableId is { } id && id != 0
            ? id
            : throw new ApiException("The API did not return the created table ID.", HttpStatusCode.BadGateway);
    }

    public async Task UpdateTableAsync(int tableId, string name, int seats, int floorId, CancellationToken cancellationToken = default)
    {
        await Api.PutAsync<object>(string.Format(AppConfig.Routes.UpdateTable, tableId),
            new { Name = name, Seats = seats, FloorId = floorId }, authorized: true, cancellationToken: cancellationToken);
    }

    public async Task DeleteTableAsync(int tableId, CancellationToken cancellationToken = default)
    {
        await Api.DeleteAsync<object>(string.Format(AppConfig.Routes.DeleteTable, tableId),
            authorized: true, cancellationToken: cancellationToken);
    }

    public async Task UpdateTableStatusAsync(int tableId, string status, CancellationToken cancellationToken = default)
    {
        await Api.PutAsync<object>(string.Format(AppConfig.Routes.UpdateTableStatus, tableId),
            new { Status = status }, authorized: true, cancellationToken: cancellationToken);
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        try { await Api.PostAsync<object>(AppConfig.Routes.SignOut, authorized: true, cancellationToken: cancellationToken); }
        finally
        {
            SecureStorage.Default.Remove(AppConfig.Security.AccessTokenStorageKey);
            SecureStorage.Default.Remove(AppConfig.Security.RefreshTokenStorageKey);
            RestaurantSession.Clear();
        }
    }


}


public sealed class ReportsSummary
{
    public decimal PaidRevenue { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal Discounts { get; set; }
    public decimal TaxAmount { get; set; }
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int UnpaidBills { get; set; }
    public int TotalOrders { get; set; }
    public int CompletedOrders { get; set; }
    public int OpenOrders { get; set; }
    public int CancelledOrders { get; set; }
    public int Reservations { get; set; }
}

public sealed class ReportPaymentRow
{
    public string PaymentMethod { get; set; } = "";
    public int PaymentCount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class ReportOrderStatusRow
{
    public string Status { get; set; } = "";
    public int OrderCount { get; set; }
    public decimal OrderValue { get; set; }
}

public sealed class ReportStaffPerformanceRow
{
    public int UserId { get; set; }
    public string StaffName { get; set; } = "";
    public int OrderCount { get; set; }
    public int CompletedOrders { get; set; }
    public decimal CompletedSales { get; set; }
}
