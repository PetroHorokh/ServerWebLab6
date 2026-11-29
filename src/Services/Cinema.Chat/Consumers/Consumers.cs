using Cinema.Chat.Data;
using Cinema.Chat.Services;
using Cinema.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Chat.Consumers;

internal sealed class MovieChangedConsumer(ChatDbContext db) : IConsumer<MovieChanged>
{
    public async Task Consume(ConsumeContext<MovieChanged> context)
    {
        var movie = context.Message;
        var replica = await db.Movies.FindAsync([movie.Id], context.CancellationToken);
        if (replica is null)
        {
            replica = new MovieReplica { Id = movie.Id };
            db.Movies.Add(replica);
        }

        replica.Title = movie.Title;
        await db.SaveChangesAsync(context.CancellationToken);
    }
}

internal sealed class MovieDeletedConsumer(ChatDbContext db) : IConsumer<MovieDeleted>
{
    public async Task Consume(ConsumeContext<MovieDeleted> context)
    {
        var movieId = context.Message.Id;
        var authorIds = await db.Messages
            .Where(m => m.MovieId == movieId)
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync(context.CancellationToken);

        await db.Movies.Where(m => m.Id == movieId).ExecuteDeleteAsync(context.CancellationToken);

        await ChatService.PublishMessageCountsAsync(db, context, authorIds);
    }
}

internal sealed class UserChangedConsumer(ChatDbContext db) : IConsumer<UserChanged>
{
    public async Task Consume(ConsumeContext<UserChanged> context)
    {
        var user = context.Message;
        var replica = await db.Users.FindAsync([user.Id], context.CancellationToken);
        if (replica is { IsDeleted: true })
        {
            return;
        }

        if (replica is null)
        {
            replica = new UserReplica { Id = user.Id };
            db.Users.Add(replica);
        }

        replica.DisplayName = user.DisplayName;
        replica.Role = user.Role;
        replica.IsLockedByAdmin = user.IsLockedByAdmin;
        await db.SaveChangesAsync(context.CancellationToken);
    }
}

internal sealed class UserDeletedConsumer(ChatDbContext db) : IConsumer<UserDeleted>
{
    public async Task Consume(ConsumeContext<UserDeleted> context)
    {
        var userId = context.Message.Id;
        await db.Messages.Where(m => m.UserId == userId).ExecuteDeleteAsync(context.CancellationToken);

        var replica = await db.Users.FindAsync([userId], context.CancellationToken);
        if (replica is null)
        {
            db.Users.Add(new UserReplica { Id = userId, DisplayName = "Deleted user", IsDeleted = true });
        }
        else
        {
            replica.IsDeleted = true;
            replica.IsLockedByAdmin = false;
        }

        await db.SaveChangesAsync(context.CancellationToken);
    }
}

internal sealed class SyncRequestedConsumer(ChatDbContext db) : IConsumer<SyncRequested>
{
    public async Task Consume(ConsumeContext<SyncRequested> context)
    {
        var userIds = await db.Users.Where(u => !u.IsDeleted).Select(u => u.Id).ToListAsync(context.CancellationToken);
        await ChatService.PublishMessageCountsAsync(db, context, userIds);
    }
}
