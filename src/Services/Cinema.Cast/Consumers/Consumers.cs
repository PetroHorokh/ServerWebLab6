using Cinema.Cast.Data;
using Cinema.Cast.Services;
using Cinema.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Cast.Consumers;

internal sealed class MovieChangedConsumer(CastDbContext db) : IConsumer<MovieChanged>
{
    public async Task Consume(ConsumeContext<MovieChanged> context)
    {
        var movie = context.Message;
        var replica = await db.Movies.FindAsync([movie.Id], context.CancellationToken);
        if (replica is { } existing && existing.Title == movie.Title && existing.ReleaseYear == movie.ReleaseYear)
        {
            return;
        }

        if (replica is null)
        {
            replica = new MovieReplica { Id = movie.Id };
            db.Movies.Add(replica);
        }

        replica.Title = movie.Title;
        replica.ReleaseYear = movie.ReleaseYear;
        await db.SaveChangesAsync(context.CancellationToken);

        await RoleRepublisher.PublishAsync(context, db.Roles.Where(r => r.MovieId == movie.Id));
    }
}

internal sealed class ActorChangedConsumer(CastDbContext db) : IConsumer<ActorChanged>
{
    public async Task Consume(ConsumeContext<ActorChanged> context)
    {
        var actor = context.Message;
        var replica = await db.Actors.FindAsync([actor.Id], context.CancellationToken);
        if (replica is { } existing && existing.FirstName == actor.FirstName && existing.LastName == actor.LastName)
        {
            return;
        }

        if (replica is null)
        {
            replica = new ActorReplica { Id = actor.Id };
            db.Actors.Add(replica);
        }

        replica.FirstName = actor.FirstName;
        replica.LastName = actor.LastName;
        await db.SaveChangesAsync(context.CancellationToken);

        await RoleRepublisher.PublishAsync(context, db.Roles.Where(r => r.ActorId == actor.Id));
    }
}

internal sealed class MovieDeletedConsumer(CastDbContext db) : IConsumer<MovieDeleted>
{
    public async Task Consume(ConsumeContext<MovieDeleted> context)
    {
        var movieId = context.Message.Id;
        var actorIds = await db.Roles.Where(r => r.MovieId == movieId).Select(r => r.ActorId).ToListAsync(context.CancellationToken);

        await db.Movies.Where(m => m.Id == movieId).ExecuteDeleteAsync(context.CancellationToken);

        await context.PublishBatch(actorIds.Select(actorId => new RoleDeleted(movieId, actorId)), context.CancellationToken);
    }
}

internal sealed class ActorDeletedConsumer(CastDbContext db) : IConsumer<ActorDeleted>
{
    public async Task Consume(ConsumeContext<ActorDeleted> context)
    {
        var actorId = context.Message.Id;
        var movieIds = await db.Roles.Where(r => r.ActorId == actorId).Select(r => r.MovieId).ToListAsync(context.CancellationToken);

        await db.Actors.Where(a => a.Id == actorId).ExecuteDeleteAsync(context.CancellationToken);

        await context.PublishBatch(movieIds.Select(movieId => new RoleDeleted(movieId, actorId)), context.CancellationToken);
    }
}

internal sealed class SyncRequestedConsumer(CastDbContext db) : IConsumer<SyncRequested>
{
    public Task Consume(ConsumeContext<SyncRequested> context) =>
        RoleRepublisher.PublishAsync(context, db.Roles);
}

internal static class RoleRepublisher
{
    public static async Task PublishAsync(ConsumeContext context, IQueryable<Role> roles)
    {
        var details = await RoleService.WithDetails(roles.AsNoTracking()).ToListAsync(context.CancellationToken);
        await context.PublishBatch(details.Select(RoleService.ToEvent), context.CancellationToken);
    }
}
