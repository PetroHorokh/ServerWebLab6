namespace Cinema.Contracts;

public sealed record RoleChanged(
    Guid MovieId,
    Guid ActorId,
    string MovieTitle,
    int MovieReleaseYear,
    string ActorFirstName,
    string ActorLastName,
    string? CharacterName,
    bool IsLeadRole,
    int? BillingOrder);

public sealed record RoleDeleted(Guid MovieId, Guid ActorId);
