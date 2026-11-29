using System.ComponentModel.DataAnnotations;
using Cinema.ServiceDefaults;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Movies.Data;

internal sealed class Movie : AuditableEntity
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(MovieConstraints.TitleMaxLength)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(MovieConstraints.GenreMaxLength)]
    public string Genre { get; set; } = string.Empty;

    [Range(MovieConstraints.MinReleaseYear, MovieConstraints.MaxReleaseYear)]
    public int ReleaseYear { get; set; }

    [Range(MovieConstraints.MinDurationMinutes, MovieConstraints.MaxDurationMinutes)]
    public int DurationMinutes { get; set; }

    [StringLength(MovieConstraints.DirectorMaxLength)]
    public string? Director { get; set; }

    [Range(MovieConstraints.MinRating, MovieConstraints.MaxRating)]
    [Precision(MovieConstraints.RatingPrecision, MovieConstraints.RatingScale)]
    public decimal? Rating { get; set; }

    [StringLength(MovieConstraints.DescriptionMaxLength)]
    public string? Description { get; set; }

    public ICollection<CastMember> Cast { get; set; } = new List<CastMember>();
}

internal sealed class CastMember
{
    public Guid MovieId { get; set; }

    public Guid ActorId { get; set; }

    [Required]
    [StringLength(CastConstraints.ActorNameMaxLength)]
    public string ActorFirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(CastConstraints.ActorNameMaxLength)]
    public string ActorLastName { get; set; } = string.Empty;

    [StringLength(CastConstraints.CharacterNameMaxLength)]
    public string? CharacterName { get; set; }

    public bool IsLeadRole { get; set; }

    public int? BillingOrder { get; set; }
}
