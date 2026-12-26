# Phase 1 local setup

## API (DEVAPI2)

From RestaurantManagement.API, configure the bootstrap administrator only through environment variables (do not commit secrets):

```powershell
$env:Authentication__BootstrapEmail = "admin@yourrestaurant.local"
$env:Authentication__BootstrapPassword = "use-a-long-unique-password"
$env:Authentication__JwtSigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet run
```

The API listens on http://localhost:5078 in the supplied http launch profile. Verify /health.

The Phase 1 bootstrap login is a single server-configured administrator, not a tenant/user-management system. Real users and password hashes belong in the restaurant database when the identity module is implemented. The dashboard endpoint currently returns zero/empty values by design: it is an authenticated live API contract, not seeded sample sales.

## UI (DEVUI2)

From RestaurantManagement.UI2:

```powershell
dotnet restore
dotnet build -f net10.0-windows10.0.19041.0
dotnet run --no-build --project RestaurantManagement.UI2.csproj -f net10.0-windows10.0.19041.0
```

The Windows login page calls http://localhost:5078. Android emulator uses http://10.0.2.2:5078; a physical device requires the development PC LAN address and a firewall rule.

Theme selection (System/Light/Dark) is stored per device. Access tokens use MAUI SecureStorage.
