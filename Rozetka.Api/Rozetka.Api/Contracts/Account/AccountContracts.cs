using System.ComponentModel.DataAnnotations;
using Rozetka.Application.Account.Models;

namespace Rozetka.Api.Contracts.Account
{
    internal static class AccountValidation
    {
        public const int EmailMaxLength = 256;
        public const int NameMaxLength = 50;
        public const int PasswordMinLength = 8;
        public const int PasswordMaxLength = 100;

        /// <summary>At least one lowercase, one uppercase Latin letter, one digit and one other character.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$";
        public const string PasswordPatternMessage = "Пароль має містити велику й малу латинські літери, цифру та спецсимвол.";

        public const string PhonePattern = @"^\+?[0-9]{10,15}$";
    }

    public sealed record LoginRequest
    {
        [Required(ErrorMessage = "Email обов'язковий.")]
        [EmailAddress(ErrorMessage = "Некоректний формат email.")]
        [MaxLength(AccountValidation.EmailMaxLength)]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Пароль обов'язковий.")]
        [MaxLength(AccountValidation.PasswordMaxLength)]
        public string Password { get; init; } = string.Empty;
    }

    public sealed record RegisterRequest
    {
        [Required(ErrorMessage = "Ім'я обов'язкове.")]
        [MaxLength(AccountValidation.NameMaxLength, ErrorMessage = "Ім'я занадто довге.")]
        public string FirstName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Прізвище обов'язкове.")]
        [MaxLength(AccountValidation.NameMaxLength, ErrorMessage = "Прізвище занадто довге.")]
        public string LastName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Email обов'язковий.")]
        [EmailAddress(ErrorMessage = "Некоректний формат email.")]
        [MaxLength(AccountValidation.EmailMaxLength, ErrorMessage = "Email занадто довгий.")]
        public string Email { get; init; } = string.Empty;

        [RegularExpression(AccountValidation.PhonePattern, ErrorMessage = "Некоректний номер телефону.")]
        public string? PhoneNumber { get; init; }

        [Required(ErrorMessage = "Пароль обов'язковий.")]
        [StringLength(AccountValidation.PasswordMaxLength, MinimumLength = AccountValidation.PasswordMinLength,
            ErrorMessage = "Пароль має містити від 8 до 100 символів.")]
        [RegularExpression(AccountValidation.PasswordPattern, ErrorMessage = AccountValidation.PasswordPatternMessage)]
        public string Password { get; init; } = string.Empty;

        [Required(ErrorMessage = "Підтвердження пароля обов'язкове.")]
        [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються.")]
        public string ConfirmPassword { get; init; } = string.Empty;
    }

    public sealed record GoogleLoginRequest
    {
        /// <summary>Google OAuth access token received by the React client.</summary>
        [Required(ErrorMessage = "Токен Google обов'язковий.")]
        public string Token { get; init; } = string.Empty;
    }

    public sealed record ForgotPasswordRequest
    {
        [Required(ErrorMessage = "Email обов'язковий.")]
        [EmailAddress(ErrorMessage = "Некоректний формат email.")]
        [MaxLength(AccountValidation.EmailMaxLength)]
        public string Email { get; init; } = string.Empty;
    }

    public sealed record ResetPasswordRequest
    {
        [Required(ErrorMessage = "Email обов'язковий.")]
        [EmailAddress(ErrorMessage = "Некоректний формат email.")]
        public string Email { get; init; } = string.Empty;

        /// <summary>Token from the reset link (Base64Url), passed as is.</summary>
        [Required(ErrorMessage = "Токен обов'язковий.")]
        public string Token { get; init; } = string.Empty;

        [Required(ErrorMessage = "Пароль обов'язковий.")]
        [StringLength(AccountValidation.PasswordMaxLength, MinimumLength = AccountValidation.PasswordMinLength,
            ErrorMessage = "Пароль має містити від 8 до 100 символів.")]
        [RegularExpression(AccountValidation.PasswordPattern, ErrorMessage = AccountValidation.PasswordPatternMessage)]
        public string Password { get; init; } = string.Empty;

        [Required(ErrorMessage = "Підтвердження пароля обов'язкове.")]
        [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються.")]
        public string ConfirmPassword { get; init; } = string.Empty;
    }

    public sealed record UpdateProfileRequest
    {
        [Required(ErrorMessage = "Ім'я обов'язкове.")]
        [MaxLength(AccountValidation.NameMaxLength, ErrorMessage = "Ім'я занадто довге.")]
        public string FirstName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Прізвище обов'язкове.")]
        [MaxLength(AccountValidation.NameMaxLength, ErrorMessage = "Прізвище занадто довге.")]
        public string LastName { get; init; } = string.Empty;

        [RegularExpression(AccountValidation.PhonePattern, ErrorMessage = "Некоректний номер телефону.")]
        public string? PhoneNumber { get; init; }
    }

    public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc)
    {
        public static AuthResponse From(AccessToken token) => new(token.Token, token.ExpiresAtUtc);
    }

    public sealed record MessageResponse(string Message);

    public sealed record ProfileResponse(
        int Id,
        string Email,
        string? FirstName,
        string? LastName,
        string? PhoneNumber,
        string? AvatarUrl,
        bool EmailConfirmed,
        DateTime CreatedAtUtc,
        IReadOnlyList<string> Roles)
    {
        public static ProfileResponse From(UserProfile profile) =>
            new(
                profile.Id,
                profile.Email,
                profile.FirstName,
                profile.LastName,
                profile.PhoneNumber,
                profile.AvatarUrl,
                profile.EmailConfirmed,
                profile.CreatedAtUtc,
                profile.Roles);
    }
}
