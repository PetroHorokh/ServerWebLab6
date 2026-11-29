using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Cinema.Actors.Models;

/// <summary>The fields of a new actor.</summary>
public class ActorCreateModel : IValidatableObject
{
    /// <summary>The actor's first name.</summary>
    [Required]
    [StringLength(ActorConstraints.FirstNameMaxLength)]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>The actor's last name.</summary>
    [Required]
    [StringLength(ActorConstraints.LastNameMaxLength)]
    public string LastName { get; set; } = string.Empty;

    /// <summary>The date of birth; it can't be in the future.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>The actor's nationality, for example "British".</summary>
    [StringLength(ActorConstraints.NationalityMaxLength)]
    public string? Nationality { get; set; }

    /// <summary>A short biography.</summary>
    [StringLength(ActorConstraints.BiographyMaxLength)]
    public string? Biography { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            yield return new ValidationResult("Date of birth cannot be in the future.", [nameof(DateOfBirth)]);
        }
    }
}

/// <summary>The new fields of an existing actor. The actor's ID comes from the URL.</summary>
public class ActorUpdateModel : ActorCreateModel
{
    [JsonIgnore]
    public Guid Id { get; set; }
}

/// <summary>An actor's ID and name.</summary>
public class ActorSummaryViewModel
{
    /// <summary>The actor's ID.</summary>
    public Guid Id { get; set; }

    /// <summary>The actor's first name.</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>The actor's last name.</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>The first and last name.</summary>
    public string FullName => $"{FirstName} {LastName}";
}

/// <summary>A movie an actor plays in.</summary>
public class MovieSummaryViewModel
{
    /// <summary>The movie's ID.</summary>
    public Guid Id { get; set; }

    /// <summary>The movie's title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The year the movie was released.</summary>
    public int ReleaseYear { get; set; }

    /// <summary>The title followed by the release year in parentheses.</summary>
    public string DisplayName => $"{Title} ({ReleaseYear})";
}

/// <summary>An actor with the movies they play in.</summary>
public class ActorViewModel : ActorSummaryViewModel
{
    /// <summary>The date of birth.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>The actor's nationality.</summary>
    public string? Nationality { get; set; }

    /// <summary>A short biography.</summary>
    public string? Biography { get; set; }

    /// <summary>The actor's movies, oldest first.</summary>
    public List<MovieSummaryViewModel> Movies { get; set; } = [];
}
