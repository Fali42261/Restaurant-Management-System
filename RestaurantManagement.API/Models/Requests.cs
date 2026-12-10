namespace RestaurantManagement.API.Models;

public sealed record OwnerRegistration(string FullName, string Email, string MobileNumber, string Password, string RestaurantName);
public sealed record LoginRequest(string EmailOrMobile, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword);
public sealed record ChangePasswordRequest(string Email, string CurrentPassword, string NewPassword);
public sealed record CreateProductRequest(string Name, string Category, string? Description, decimal Price, string? ImageUrl);
public sealed record CreateFloorRequest(string Name);
public sealed record UpdateFloorRequest(string Name);
public sealed record UpdateTableRequest(string Name, int Seats, int FloorId);
public sealed record UpdateOrderRequest(string? CustomerName, string OrderType, int? TableId, string Status);
public sealed record CreateTableRequest(string Name, int Seats, int FloorId);
public sealed record CreateOrderRequest(string? CustomerName, string OrderType, int? TableId, decimal Discount, decimal Tax, string PaymentMethod, decimal CashReceived, List<OrderItemRequest> Items);
public sealed record OrderItemRequest(int ProductId, int Quantity, decimal UnitPrice, string? Notes);
public sealed record CreateReservationRequest(string GuestName, string MobileNumber, DateTime ReservationDate, TimeSpan ReservationTime, int GuestCount, int? TableId, string? Notes);
public sealed record CreateBillRequest(int? OrderId, string CustomerName, string OrderType, decimal Subtotal, decimal Discount, decimal Tax, decimal Total, string PaymentMethod, decimal AmountPaid);
public sealed record UpdateStatusRequest(string Status);
public sealed record UpdateRestaurantAccountRequest(string RestaurantName,string? Email,string? PhoneNumber,string? AddressLine1,string? City,string? State,string? PostalCode,string? Country,string? TimeZoneId);
public sealed record AccountPreferencesRequest(string Currency,string TimeZoneId,bool EmailNotifications,bool OrderAlerts);
public sealed record CreateRoleRequest(string RoleName,string? Description);
public sealed record UpdateRolePermissionsRequest(List<int> PermissionIds);
public sealed record UpdateRestaurantAccountRequest(string RestaurantName,string? Email,string? PhoneNumber,string? AddressLine1,string? City,string? State,string? PostalCode,string? Country,string? TimeZoneId);
public sealed record AccountPreferencesRequest(string Currency,string TimeZoneId,bool EmailNotifications,bool OrderAlerts);
public sealed record CreateRoleRequest(string RoleName,string? Description);
public sealed record UpdateRolePermissionsRequest(List<int> PermissionIds);
public sealed record CreateInventoryItemRequest(string Name, string Unit, decimal OpeningStock, decimal ReorderLevel, decimal CostPrice);
public sealed record StockMovementRequest(int ItemId, string MovementType, decimal Quantity, string? Reference, string? Notes);
public sealed record CreateSupportTicketRequest(string Subject, string Message, string Priority);
public sealed record UpdateStaffRequest(string FullName, string Email, string MobileNumber, string Role, bool IsActive);

public sealed record UpdateInventoryItemRequest(string Name,string Unit,decimal ReorderLevel,decimal CostPrice,bool IsActive);

public sealed record ReplaceOrderItemsRequest(List<OrderItemRequest> Items);

public sealed record CreateRestaurantRequest(string Name, string MobileNumber, string Address, TimeSpan OpeningTime, TimeSpan ClosingTime, string[] OperatingDays);
public sealed record CreateStaffRequest(string FullName, string Email, string MobileNumber, string Password, string Role);
