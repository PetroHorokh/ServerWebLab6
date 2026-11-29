using System.ComponentModel.DataAnnotations;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Identity;

namespace Cinema.Identity.Data;

internal sealed class ApplicationUser : IdentityUser<Guid>
{
    public UserIdentity? Profile { get; set; }
}

internal sealed class UserIdentity : AuditableEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    [Required]
    [StringLength(UserProfileConstraints.DisplayNameMaxLength, MinimumLength = UserProfileConstraints.DisplayNameMinLength)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [StringLength(UserProfileConstraints.FirstNameMaxLength)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(UserProfileConstraints.LastNameMaxLength)]
    public string LastName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    [Range(0, int.MaxValue)]
    public int ChatMessageCount { get; set; }
}
