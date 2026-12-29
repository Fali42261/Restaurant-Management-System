using System.Collections.ObjectModel;
using System.Windows.Input;
using RestaurantManagement.UI2.Models;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2.ViewModels;

public sealed class KitchenViewModel : BaseViewModel
{
    private readonly IPosOrderService _orders;
    private string _errorMessage = string.Empty;
    private bool _isBusy;

    public KitchenViewModel(IPosOrderService orders)
    {
        _orders = orders;
        RefreshCommand = new AsyncRelayCommand(LoadAsync, () => !IsBusy);
        AdvanceCommand = new Command<PosKotTicket>(async ticket => await AdvanceAsync(ticket),
            ticket => ticket is not null && !IsBusy);
    }

    public ObservableCollection<PosKotTicket> Tickets { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand AdvanceCommand { get; }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                (RefreshCommand as AsyncRelayCommand)?.NotifyCanExecuteChanged();
                (AdvanceCommand as Command<PosKotTicket>)?.ChangeCanExecute();
            }
        }
    }

    public Task OnAppearingAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var tickets = await _orders.GetKitchenTicketsAsync();
            Tickets.Clear();
            foreach (var ticket in tickets) Tickets.Add(ticket);
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    private async Task AdvanceAsync(PosKotTicket? ticket)
    {
        if (ticket is null || IsBusy) return;
        var next = ticket.Status switch
        {
            "Pending" => "Preparing",
            "Preparing" => "Ready",
            "Ready" => "Served",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(next)) return;
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            await _orders.UpdateKotStatusAsync(ticket.Id, next);
            await LoadAfterBusyAsync();
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    private async Task LoadAfterBusyAsync()
    {
        var tickets = await _orders.GetKitchenTicketsAsync();
        Tickets.Clear();
        foreach (var ticket in tickets) Tickets.Add(ticket);
    }
}