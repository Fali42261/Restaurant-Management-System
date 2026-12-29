namespace SwapDigit.Application.Configuration;

/// <summary>Single source of truth for API routes, configuration keys and shared defaults.</summary>
public static class ApiConfiguration
{
    public const string DatabaseName = "SwapDigitClone";

    public static class Keys
    {
        public const string DefaultConnectionName = "DefaultConnection";
        public const string JwtSigningKey = "Authentication:JwtSigningKey";
        public const string Issuer = "Authentication:Issuer";
        public const string Audience = "Authentication:Audience";
        public const string PublicBaseUrl = "Api:PublicBaseUrl";
    }

    public static class Defaults
    {
        public const string Issuer = "SwapDigit";
        public const string Audience = "SwapDigit.UI";
        public const int JwtLifetimeMinutes = 15;
        public const int RefreshTokenLifetimeDays = 30;
        public const int JwtClockSkewMinutes = 1;
        public const int MinimumSigningKeyLength = 32;
        public const int MaximumSyncBatchSize = 100;
    }

    public static class Routes
    {
        public const string Health = "api/health";
        public const string HealthCheck = "health";
        public const string Auth = "api/auth";
        public const string RegisterOwner = "owner/register";
        public const string Login = "login";
        public const string Refresh = "refresh";
        public const string Profile = "me";
        public const string ChangePassword = "change-password";
        public const string RequestPasswordResetOtp = "forgot-password/request-otp";
        public const string VerifyPasswordResetOtp = "forgot-password/verify-otp";
        public const string ResetPassword = "reset-password";
        public const string Logout = "logout";
        public const string Dashboard = "api/dashboard";
        public const string DashboardSummary = "summary";
        public const string Sync = "api/sync";
        public const string SyncPush = "push";
        public const string SyncPull = "pull";
    }
}