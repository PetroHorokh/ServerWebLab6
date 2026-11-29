using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Cinema.Movies.Models;

/// <summary>The fields of a new movie.</summary>
public class MovieCreateModel
{
    /// <summary>The movie's title.</summary>
    [Required]
    [StringLength(MovieConstraints.TitleMaxLength)]
    public string Title { get; set; } = string.Empty;

    /// <summary>The movie's genre, for example "Sci-Fi".</summary>
    [Required]
    [StringLength(MovieConstraints.GenreMaxLength)]
    public string Genre { get; set; } = string.Empty;

    /// <summary>The year the movie was released.</summary>
    [Required]
    [Range(MovieConstraints.MinReleaseYear, MovieConstraints.MaxReleaseYear)]
    public int? ReleaseYear { get; set; }

    /// <summary>The running time in minutes.</summary>
    [Required]
    [Range(MovieConstraints.MinDurationMinutes, MovieConstraints.MaxDurationMinutes)]
    public int? DurationMinutes { get; set; }

    /// <summary>The movie's director.</summary>
    [StringLength(MovieConstraints.DirectorMaxLength)]
    public string? Director { get; set; }

    /// <summary>The rating from 0 to 10 with one decimal place.</summary>
    [Range(MovieConstraints.MinRating, MovieConstraints.MaxRating)]
    public decimal? Rating { get; set; }

    /// <summary>A short plot description.</summary>
    [StringLength(MovieConstraints.DescriptionMaxLength)]
    public string? Description { get; set; }
}

/// <summary>The new fields of an existing movie. The movie's ID comes from the URL.</summary>
public class MovieUpdateModel : MovieCreateModel
{
    [JsonIgnore]
    public Guid Id { get; set; }
}

/// <summary>A movie's ID, title and release year.</summary>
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

/// <summary>An actor of a movie, by name.</summary>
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

/// <summary>A movie with the names of its actors, lead roles first, then by billing order.</summary>
public class MovieViewModel : MovieSummaryViewModel
{
    /// <summary>The movie's genre.</summary>
    public string Genre { get; set; } = string.Empty;

    /// <summary>The running time in minutes.</summary>
    public int DurationMinutes { get; set; }

    /// <summary>The movie's director.</summary>
    public string? Director { get; set; }

    /// <summary>The rating from 0 to 10.</summary>
    public decimal? Rating { get; set; }

    /// <summary>A short plot description.</summary>
    public string? Description { get; set; }

    /// <summary>The movie's actors, lead roles first, then by billing order.</summary>
    public List<ActorSummaryViewModel> Actors { get; set; } = [];
}

/// <summary>One role in a movie's cast.</summary>
public class CastMemberViewModel
{
    /// <summary>The actor's ID.</summary>
    public Guid ActorId { get; set; }

    /// <summary>The actor's first name.</summary>
    public string ActorFirstName { get; set; } = string.Empty;

    /// <summary>The actor's last name.</summary>
    public string ActorLastName { get; set; } = string.Empty;

    /// <summary>The character the actor plays.</summary>
    public string? CharacterName { get; set; }

    /// <summary>True for a lead role.</summary>
    public bool IsLeadRole { get; set; }

    /// <summary>The actor's position in the credits.</summary>
    public int? BillingOrder { get; set; }

    /// <summary>The actor's first and last name.</summary>
    public string ActorFullName => $"{ActorFirstName} {ActorLastName}";
}

/// <summary>A movie with its full cast.</summary>
public class MovieDetailsViewModel : MovieViewModel
{
    /// <summary>The roles in the movie, lead roles first, then by billing order.</summary>
    public List<CastMemberViewModel> Cast { get; set; } = [];
}
