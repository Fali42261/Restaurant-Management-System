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
        if (_viewModel.LoadCommand.CanExecute(null))
            _viewModel.LoadCommand.Execute(null);

        await Task.CompletedTask;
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
            if (stream.Length > 5 * 1024 * 1024)
            {
                await DisplayAlert("Image too large", "Please select an image smaller than 5 MB.", "OK");
                return;
            }

            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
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
