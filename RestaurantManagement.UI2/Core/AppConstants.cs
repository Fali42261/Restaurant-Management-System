namespace RestaurantManagement.UI2.Core;

/// <summary>
/// Centralized application-wide constants. Keep persistent storage keys stable:
/// changing an existing value would make previously saved sessions inaccessible.
/// </summary>
public static class AppConstants
{
    public static class StorageKeys
    {
        public const string CachedProfile = "swapdigit_cached_owner_profile";
        public const string OfflineSessionExpires = "swapdigit_offline_session_expires_utc";
        public const string OfflineSessionActive = "swapdigit_offline_session_active";
        public const string AccessTokenExpires = "swapdigit_access_token_expires_utc";
    }
}
