using System.ComponentModel.DataAnnotations;
using Cinema.ServiceDefaults;

namespace Cinema.Actors.Data;

internal sealed class Actor : AuditableEntity
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(ActorConstraints.FirstNameMaxLength)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(ActorConstraints.LastNameMaxLength)]
    public string LastName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    [StringLength(ActorConstraints.NationalityMaxLength)]
    public string? Nationality { get; set; }

    [StringLength(ActorConstraints.BiographyMaxLength)]
    public string? Biography { get; set; }

    public ICollection<FilmographyEntry> Movies { get; set; } = new List<FilmographyEntry>();
}

internal sealed class FilmographyEntry
{
    public Guid ActorId { get; set; }

    public Guid MovieId { get; set; }

    [Required]
    [StringLength(FilmographyConstraints.MovieTitleMaxLength)]
    public string MovieTitle { get; set; } = string.Empty;

    public int MovieReleaseYear { get; set; }
}
