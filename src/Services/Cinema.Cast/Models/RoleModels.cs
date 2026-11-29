using System.ComponentModel.DataAnnotations;

namespace Cinema.Cast.Models;

/// <summary>A new role: which actor plays whom in which movie.</summary>
public class MovieActorCreateModel
{
    /// <summary>The movie's ID.</summary>
    [Required(ErrorMessage = "Select a movie.")]
    public Guid? MovieId { get; set; }

    /// <summary>The actor's ID.</summary>
    [Required(ErrorMessage = "Select an actor.")]
    public Guid? ActorId { get; set; }

    /// <summary>The character the actor plays.</summary>
    [StringLength(RoleConstraints.CharacterNameMaxLength)]
    public string? CharacterName { get; set; }

    /// <summary>True for a lead role.</summary>
    public bool IsLeadRole { get; set; }

    /// <summary>The actor's position in the credits, from 1 to 999.</summary>
    [Range(RoleConstraints.MinBillingOrder, RoleConstraints.MaxBillingOrder)]
    public int? BillingOrder { get; set; }
}

/// <summary>The new details of a role. <c>movieId</c> and <c>actorId</c> must match the URL.</summary>
public class MovieActorUpdateModel : MovieActorCreateModel
{
}

/// <summary>A role with the names of its movie and actor.</summary>
public class MovieActorViewModel
{
    /// <summary>The movie's ID.</summary>
    public Guid MovieId { get; set; }

    /// <summary>The movie's title.</summary>
    public string MovieTitle { get; set; } = string.Empty;

    /// <summary>The year the movie was released.</summary>
    public int MovieReleaseYear { get; set; }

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

    /// <summary>The movie's title followed by its release year.</summary>
    public string MovieDisplayName => $"{MovieTitle} ({MovieReleaseYear})";

    /// <summary>The actor's first and last name.</summary>
    public string ActorFullName => $"{ActorFirstName} {ActorLastName}";
}
