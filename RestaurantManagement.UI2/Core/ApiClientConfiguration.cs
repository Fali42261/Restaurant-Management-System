namespace RestaurantManagement.UI2.Core;

/// <summary>Single source of truth for UI API addresses and endpoint routes.</summary>
public static class ApiClientConfiguration
{
    public static class BaseUrls
    {
#if ANDROID
        public const string Development = "http://10.0.2.2:5078/";
#else
        public const string Development = "http://localhost:5078/";
#endif
        public const string Production = "https://api.swapdigit.com/";
    }

    public static class Routes
    {
        public const string Login = "api/auth/login";
        public const string RegisterOwner = "api/auth/owner/register";
        public const string Profile = "api/auth/me";
        public const string Refresh = "api/auth/refresh";
        public const string ChangePassword = "api/auth/change-password";
        public const string RequestPasswordResetOtp = "api/auth/forgot-password/request-otp";
        public const string VerifyPasswordResetOtp = "api/auth/forgot-password/verify-otp";
        public const string ResetPassword = "api/auth/reset-password";
        public const string Logout = "api/auth/logout";
        public const string SyncPush = "api/sync/push";
        public const string SyncPull = "api/sync/pull";
    }

    public const string AccessTokenStorageKey = "swapdigit_access_token";
    public const string RefreshTokenStorageKey = "swapdigit_refresh_token";
    public const string OwnerIdStorageKey = "swapdigit_owner_id";
    public const string DeviceIdStorageKey = "swapdigit_device_id";
    public const int SyncBatchSize = 50;
    public const string SyncPullCursorStorageKey = "swapdigit_sync_pull_cursor";
}