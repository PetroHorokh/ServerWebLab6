using System.ComponentModel.DataAnnotations;
using Cinema.ServiceDefaults;

namespace Cinema.Cast.Data;

internal sealed class Role : AuditableEntity
{
    public Guid MovieId { get; set; }

    public Guid ActorId { get; set; }

    [StringLength(RoleConstraints.CharacterNameMaxLength)]
    public string? CharacterName { get; set; }

    public bool IsLeadRole { get; set; }

    [Range(RoleConstraints.MinBillingOrder, RoleConstraints.MaxBillingOrder)]
    public int? BillingOrder { get; set; }

    public MovieReplica Movie { get; set; } = null!;

    public ActorReplica Actor { get; set; } = null!;
}

internal sealed class MovieReplica
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(ReplicaConstraints.MovieTitleMaxLength)]
    public string Title { get; set; } = string.Empty;

    public int ReleaseYear { get; set; }
}

internal sealed class ActorReplica
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(ReplicaConstraints.ActorNameMaxLength)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(ReplicaConstraints.ActorNameMaxLength)]
    public string LastName { get; set; } = string.Empty;
}
