namespace Cinema.Contracts;

public sealed record MovieChanged(Guid Id, string Title, int ReleaseYear);

public sealed record MovieDeleted(Guid Id);
