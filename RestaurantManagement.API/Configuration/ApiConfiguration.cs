namespace SwapDigit.Api.Configuration;

/// <summary>
/// Single source of truth for API configuration keys, defaults and HTTP route segments.
/// Secret values are supplied through User Secrets or environment variables, never source code.
/// </summary>
public static class ApiConfiguration
{
    public static class Keys
    {
        public const string ConnectionStringsSection = "ConnectionStrings";
        public const string DefaultConnection = "DefaultConnection";
        public const string AuthenticationSection = "Authentication";
        public const string JwtSigningKey = "Authentication:JwtSigningKey";
        public const string Issuer = "Authentication:Issuer";
        public const string Audience = "Authentication:Audience";
        public const string BootstrapEmail = "Authentication:BootstrapEmail";
        public const string BootstrapPassword = "Authentication:BootstrapPassword";
        public const string PublicBaseUrl = "Api:PublicBaseUrl";
    }

    public static class Defaults
    {
        public const string Issuer = "SwapDigit";
        public const string Audience = "SwapDigit.UI";
        public const int JwtLifetimeHours = 8;
        public const int JwtClockSkewMinutes = 1;
        public const int MinimumSigningKeyLength = 32;
        public const int MaximumSyncBatchSize = 100;
    }

    public static class Routes
    {
        public const string Health = "api/health";
        public const string HealthCheck = "health";
        public const string Auth = "api/auth";
        public const string Login = "login";
        public const string Dashboard = "api/dashboard";
        public const string DashboardSummary = "summary";
        public const string Sync = "api/sync";
        public const string SyncPush = "push";
    }
}
