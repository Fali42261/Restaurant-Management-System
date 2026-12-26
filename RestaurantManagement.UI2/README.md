# SwapDigit UI 2

A new .NET MAUI application isolated from the existing `RestaurantManagement.UI` project.

## Architecture

- `Core`: reusable presentation primitives.
- `Features/Dashboard`: Dashboard view and its ViewModel.
- `Features/Modules`: module catalog and navigation metadata.
- Each business module will own its own `Views`, `ViewModels`, `Models`, and `Services` folders as it is implemented.
- Views contain XAML and minimal lifecycle code only. Business rules and API calls belong in ViewModels and services.
- API integration is intentionally not wired yet; dashboard values are placeholders, not live data.

## Responsive behavior

- Phone: compact content and horizontal module navigation.
- Tablet/Desktop: persistent workspace navigation.
- Shared Teal + Navy design tokens and light/dark theme resources.

## Build

```powershell
dotnet workload install maui
dotnet restore RestaurantManagement.UI2/RestaurantManagement.UI2.csproj
dotnet build RestaurantManagement.UI2/RestaurantManagement.UI2.csproj -f net10.0-android
```
