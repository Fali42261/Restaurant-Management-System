using RestaurantManagement.UI2.ViewModels;

namespace RestaurantManagement.UI2;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadSettingsAsync();
        var encodedImage = _viewModel.Settings.ProfileSettings.ProfileImageBase64;
        if (!string.IsNullOrWhiteSpace(encodedImage))
        {
            try
            {
                var bytes = Convert.FromBase64String(encodedImage);
                ProfileImagePreview.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            }
            catch (FormatException)
            {
                ProfileImagePreview.Source = null;
            }
        }
    }

    private async void OnUploadProfileImageClicked(object sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select restaurant profile image",
                FileTypes = FilePickerFileType.Images
            });

            if (file is null)
                return;

            await using var stream = await file.OpenReadAsync();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            if (memory.Length > 5 * 1024 * 1024)
            {
                await DisplayAlert("Image too large", "Please select an image smaller than 5 MB.", "OK");
                return;
            }

            var bytes = memory.ToArray();

            _viewModel.Settings.ProfileSettings.ProfileImageBase64 = Convert.ToBase64String(bytes);
            ProfileImagePreview.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Image upload failed", ex.Message, "OK");
        }
    }
}
