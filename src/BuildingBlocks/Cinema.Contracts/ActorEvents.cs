namespace Cinema.Contracts;

public sealed record ActorChanged(Guid Id, string FirstName, string LastName);

public sealed record ActorDeleted(Guid Id);
