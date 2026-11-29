using System.ComponentModel.DataAnnotations;

namespace Cinema.Identity.Models;

/// <summary>A new member account.</summary>
public class RegisterModel : IValidatableObject
{
    /// <summary>The name shown next to the user's chat messages.</summary>
    [Required]
    [StringLength(UserProfileConstraints.DisplayNameMaxLength, MinimumLength = UserProfileConstraints.DisplayNameMinLength)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>The user's first name.</summary>
    [Required]
    [StringLength(UserProfileConstraints.FirstNameMaxLength)]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>The user's last name.</summary>
    [Required]
    [StringLength(UserProfileConstraints.LastNameMaxLength)]
    public string LastName { get; set; } = string.Empty;

    /// <summary>The date of birth, between 1900 and today.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>The email the user signs in with.</summary>
    [Required]
    [EmailAddress]
    [StringLength(UserConstraints.EmailMaxLength)]
    public string Email { get; set; } = string.Empty;

    /// <summary>The password, at least 6 characters with a digit, a lowercase and an uppercase letter and a symbol.</summary>
    [Required]
    [StringLength(UserConstraints.PasswordMaxLength, MinimumLength = UserConstraints.PasswordMinLength)]
    public string Password { get; set; } = string.Empty;

    /// <summary>The password again.</summary>
    [Required]
    [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        DateOfBirthValidation.Validate(DateOfBirth, nameof(DateOfBirth));
}

/// <summary>Credentials for signing in.</summary>
public class LoginModel
{
    /// <summary>The account's email.</summary>
    [Required]
    [EmailAddress]
    [StringLength(UserConstraints.EmailMaxLength)]
    public string Email { get; set; } = string.Empty;

    /// <summary>The account's password.</summary>
    [Required]
    public string Password { get; set; } = string.Empty;
}

/// <summary>A user as the Identity service currently stores them.</summary>
public sealed class CurrentUserResponse
{
    /// <summary>The user's ID.</summary>
    public required Guid Id { get; init; }

    /// <summary>The email the user signs in with.</summary>
    public required string Email { get; init; }

    /// <summary>The name shown next to the user's chat messages.</summary>
    public required string DisplayName { get; init; }

    /// <summary>The user's roles: <c>Admin</c> or <c>Member</c>.</summary>
    public required IReadOnlyList<string> Roles { get; init; }
}

/// <summary>An access token and the user it was issued to.</summary>
public sealed class TokenResponse
{
    /// <summary>The JWT to send as <c>Authorization: Bearer &lt;accessToken&gt;</c> to every service.</summary>
    public required string AccessToken { get; init; }

    /// <summary>Always <c>Bearer</c>.</summary>
    public string TokenType { get; init; } = "Bearer";

    /// <summary>When the token expires (UTC). Sign in again to get a new one.</summary>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>The signed-in user.</summary>
    public required CurrentUserResponse User { get; init; }
}
