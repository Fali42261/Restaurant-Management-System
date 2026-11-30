using System.Net.Mail;
using RestaurantManagement.UI.Models;

namespace RestaurantManagement.UI.Validation;

public static class AuthRequestValidator
{
    public static string? ValidateOwner(OwnerRegistrationRequest request, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(request.FullName)) return "Enter your full name.";
        if (string.IsNullOrWhiteSpace(request.RestaurantName)) return "Enter your restaurant name.";
        if (!IsValidEmail(request.Email)) return "Enter a valid email address.";
        var mobile = request.MobileNumber?.Trim() ?? string.Empty;
        var normalized = mobile.StartsWith("+", StringComparison.Ordinal) ? mobile[1..] : mobile;
        if (normalized.Length is < 10 or > 15 || !normalized.All(char.IsDigit))
            return "Enter a valid mobile number with 10 to 15 digits.";
        var passwordError = ValidatePassword(request.Password);
        if (passwordError is not null) return passwordError;
        if (!string.Equals(request.Password, confirmPassword, StringComparison.Ordinal))
            return "Password and confirm password do not match.";
        return null;
    }

    public static string? ValidateLogin(string identifier, string password)
    {
        if (string.IsNullOrWhiteSpace(identifier)) return "Enter your email or mobile number.";
        if (string.IsNullOrWhiteSpace(password)) return "Enter your password.";
        return null;
    }

    public static string? ValidateForgot(string email) =>
        IsValidEmail(email) ? null : "Enter a valid email address.";

    public static string? ValidateReset(string email, string code, string newPassword, string confirmPassword)
    {
        if (!IsValidEmail(email)) return "Enter a valid email address.";
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length < 4)
            return "Enter the verification code.";
        var passwordError = ValidatePassword(newPassword);
        if (passwordError is not null) return passwordError;
        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            return "New password and confirm password do not match.";
        return null;
    }

    public static string? ValidateChange(string email, string currentPassword, string newPassword, string confirmPassword)
    {
        if (!IsValidEmail(email)) return "Enter the email address linked to your account.";
        if (string.IsNullOrWhiteSpace(currentPassword)) return "Enter your current password.";
        var passwordError = ValidatePassword(newPassword);
        if (passwordError is not null) return passwordError;
        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            return "New password and confirm password do not match.";
        return null;
    }

    public static string? ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8 ||
            !password.Any(char.IsUpper) || !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) || !password.Any(c => !char.IsLetterOrDigit(c)))
            return "Password must contain at least 8 characters with uppercase, lowercase, number and symbol.";
        return null;
    }

    private static bool IsValidEmail(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        try
        {
            var address = new MailAddress(value.Trim());
            return address.Address.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException) { return false; }
    }
}
