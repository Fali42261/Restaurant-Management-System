using RestaurantManagement.UI2.Services;
using RestaurantManagement.UI2.ViewModels;

namespace RestaurantManagement.UI2;

public partial class MainPage : ContentPage
{
    private readonly IAuthenticationService _authenticationService;
    private readonly DashboardViewModel _viewModel;

    public MainPage(DashboardViewModel viewModel, IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _authenticationService = authenticationService;
        BindingContext = viewModel;
    }

    private async void OnChangePhotoClicked(object sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Choose a profile photo",
                FileTypes = FilePickerFileType.Images
            });
            if (file is null) return;
            var contentType = file.ContentType;
            if (string.IsNullOrWhiteSpace(contentType))
                contentType = Path.GetExtension(file.FileName).ToLowerInvariant() switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    _ => string.Empty
                };
            if (contentType is not ("image/jpeg" or "image/png" or "image/webp"))
            {
                await DisplayAlert("Unsupported image", "Choose a JPEG, PNG or WebP image.", "OK");
                return;
            }
            await using var stream = await file.OpenReadAsync();
            await _authenticationService.UploadProfileImageAsync(stream, file.FileName, contentType);
            await _viewModel.ReloadProfileAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Profile photo", ex.Message, "OK");
        }
    }
}
