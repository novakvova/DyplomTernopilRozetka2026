namespace Rozetka.Application.Account.Models
{
    /// <summary>A user account as the Application layer sees it (no Identity types).</summary>
    public sealed record UserAccount(
        int Id,
        string Email,
        string? FirstName,
        string? LastName,
        string? PhoneNumber,
        string? AvatarUrl,
        bool IsBlocked,
        bool EmailConfirmed,
        DateTime CreatedAtUtc);

    /// <summary>Data for a new account. The password and role are passed separately.</summary>
    public sealed record NewUserAccount(
        string Email,
        string? FirstName,
        string? LastName,
        string? PhoneNumber,
        string? AvatarUrl,
        bool EmailConfirmed);

    /// <summary>What an external provider (Google) says about the user.</summary>
    public sealed record ExternalUserInfo(
        string ProviderKey,
        string Email,
        bool EmailVerified,
        string? FirstName,
        string? LastName,
        string? PictureUrl);

    public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

    public sealed record UserProfile(
        int Id,
        string Email,
        string? FirstName,
        string? LastName,
        string? PhoneNumber,
        string? AvatarUrl,
        bool EmailConfirmed,
        DateTime CreatedAtUtc,
        IReadOnlyList<string> Roles);

    public sealed record PasswordResetEmail(string Email, string? FirstName, string Token);

    public enum PasswordCheckResult
    {
        Success,
        InvalidPassword,
        LockedOut
    }

    /// <summary>Outcome of an account change that the identity store may reject.</summary>
    public sealed record AccountOperationResult(bool Succeeded, IReadOnlyList<string> Errors, bool IsInvalidToken = false)
    {
        public static AccountOperationResult Success { get; } = new(true, Array.Empty<string>());

        public static AccountOperationResult Failure(IEnumerable<string> errors, bool isInvalidToken = false) =>
            new(false, errors.ToList(), isInvalidToken);
    }

    public sealed record CreateUserResult(UserAccount? User, IReadOnlyList<string> Errors)
    {
        public bool Succeeded => User is not null;
    }

    public sealed record LoginCommand(string Email, string Password);

    public sealed record RegisterCommand(
        string Email,
        string Password,
        string FirstName,
        string LastName,
        string? PhoneNumber);

    public sealed record GoogleLoginCommand(string AccessToken);

    public sealed record ForgotPasswordCommand(string Email);

    public sealed record ResetPasswordCommand(string Email, string Token, string NewPassword);

    public sealed record UpdateProfileCommand(string FirstName, string LastName, string? PhoneNumber);
}
