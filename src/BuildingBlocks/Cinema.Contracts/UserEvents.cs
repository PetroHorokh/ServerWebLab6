namespace Cinema.Contracts;

public sealed record UserChanged(Guid Id, string DisplayName, string Role, bool IsLockedByAdmin);

public sealed record UserDeleted(Guid Id);

public sealed record UserMessageCountChanged(Guid UserId, int Count);
