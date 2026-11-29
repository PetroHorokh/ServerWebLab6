using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Cinema.ServiceDefaults;

namespace Cinema.Identity.Models;

/// <summary>The profile, email and role an admin sets for a user.</summary>
public abstract class UserModelBase : IValidatableObject
{
    /// <summary>The user's first name.</summary>
    [Required]
    [StringLength(UserProfileConstraints.FirstNameMaxLength)]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>The user's last name.</summary>
    [Required]
    [StringLength(UserProfileConstraints.LastNameMaxLength)]
    public string LastName { get; set; } = string.Empty;

    /// <summary>The name shown next to the user's chat messages.</summary>
    [Required]
    [StringLength(UserProfileConstraints.DisplayNameMaxLength, MinimumLength = UserProfileConstraints.DisplayNameMinLength)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>The date of birth, between 1900 and today.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>The email the user signs in with.</summary>
    [Required]
    [EmailAddress]
    [StringLength(UserConstraints.EmailMaxLength)]
    public string Email { get; set; } = string.Empty;

    /// <summary>The user's role: <c>Admin</c> or <c>Member</c>.</summary>
    [Required]
    [AllowedValues(AppRoles.Admin, AppRoles.Member, ErrorMessage = "Select a valid role.")]
    public string Role { get; set; } = AppRoles.Member;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        DateOfBirthValidation.Validate(DateOfBirth, nameof(DateOfBirth));
}

/// <summary>A new user with an initial password.</summary>
public class UserCreateModel : UserModelBase
{
    /// <summary>The initial password.</summary>
    [Required]
    [StringLength(UserConstraints.PasswordMaxLength, MinimumLength = UserConstraints.PasswordMinLength)]
    public string Password { get; set; } = string.Empty;

    /// <summary>The initial password again.</summary>
    [Required]
    [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>The new profile, email and role of an existing user. The user's ID comes from the URL.</summary>
public class UserUpdateModel : UserModelBase
{
    [JsonIgnore]
    public Guid Id { get; set; }
}

/// <summary>A registered user.</summary>
public class UserViewModel
{
    /// <summary>The user's ID.</summary>
    public Guid Id { get; set; }

    /// <summary>The email the user signs in with.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The name shown next to the user's chat messages.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>The user's first name.</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>The user's last name.</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>The date of birth.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>The user's role: <c>Admin</c> or <c>Member</c>.</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>When the account was created (UTC).</summary>
    public DateTime? RegisteredDateTime { get; set; }

    /// <summary>Until when the account is locked (UTC); far in the future when an admin locked it.</summary>
    public DateTimeOffset? LockoutEnd { get; set; }

    /// <summary>The number of the user's chat messages that aren't deleted, as last reported by the Chat service.</summary>
    public int MessageCount { get; set; }

    /// <summary>True while the account is locked.</summary>
    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTimeOffset.UtcNow;

    /// <summary>The first and last name.</summary>
    public string FullName => $"{FirstName} {LastName}";
}
