using System.ComponentModel.DataAnnotations;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Identity;

namespace Cinema.Identity;

internal static class AccountLockout
{
    public static readonly DateTimeOffset LockedByAdminUntil = DateTimeOffset.MaxValue;

    public static bool IsLockedByAdmin(DateTimeOffset? lockoutEnd) =>
        lockoutEnd.HasValue && lockoutEnd.Value > DateTimeOffset.UtcNow.AddYears(100);
}

internal static class DateOfBirthValidation
{
    public static readonly DateOnly Earliest = new(1900, 1, 1);

    public static IEnumerable<ValidationResult> Validate(DateOnly? dateOfBirth, string memberName)
    {
        if (dateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            yield return new ValidationResult("Date of birth cannot be in the future.", [memberName]);
        }
        else if (dateOfBirth < Earliest)
        {
            yield return new ValidationResult("Enter a date of birth after 1900.", [memberName]);
        }
    }
}

internal static class IdentityResultExtensions
{
    public static string ErrorMessage(this IdentityResult result)
    {
        var duplicateEmail = result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail));
        return string.Join(" ", result.Errors
            .Where(e => !(duplicateEmail && e.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
            .Select(e => e.Description));
    }
}

internal sealed class DefaultAdminOptions
{
    public const string SectionName = "DefaultAdmin";

    public Guid Id { get; set; } = SampleCatalog.AdminId;

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string DisplayName { get; set; } = "Admin";

    public string FirstName { get; set; } = "Cinema";

    public string LastName { get; set; } = "Admin";
}
