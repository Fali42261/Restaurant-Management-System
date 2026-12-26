namespace RestaurantManagement.UI2.Services;
public interface INetworkStatusService
{
    bool IsOnline { get; }
    event EventHandler<bool>? NetworkStatusChanged;
}