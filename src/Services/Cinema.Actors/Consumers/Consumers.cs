using Cinema.Actors.Data;
using Cinema.Actors.Services;
using Cinema.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Actors.Consumers;

internal sealed class RoleChangedConsumer(ActorsDbContext db) : IConsumer<RoleChanged>
{
    public async Task Consume(ConsumeContext<RoleChanged> context)
    {
        var role = context.Message;
        if (!await db.Actors.AnyAsync(a => a.Id == role.ActorId, context.CancellationToken))
        {
            return;
        }

        var entry = await db.Filmography.FindAsync([role.ActorId, role.MovieId], context.CancellationToken);
        if (entry is null)
        {
            entry = new FilmographyEntry { ActorId = role.ActorId, MovieId = role.MovieId };
            db.Filmography.Add(entry);
        }

        entry.MovieTitle = role.MovieTitle;
        entry.MovieReleaseYear = role.MovieReleaseYear;
        await db.SaveChangesAsync(context.CancellationToken);
    }
}

internal sealed class RoleDeletedConsumer(ActorsDbContext db) : IConsumer<RoleDeleted>
{
    public Task Consume(ConsumeContext<RoleDeleted> context) =>
        db.Filmography
            .Where(f => f.ActorId == context.Message.ActorId && f.MovieId == context.Message.MovieId)
            .ExecuteDeleteAsync(context.CancellationToken);
}

internal sealed class SyncRequestedConsumer(ActorsDbContext db) : IConsumer<SyncRequested>
{
    public async Task Consume(ConsumeContext<SyncRequested> context)
    {
        var actors = await db.Actors.AsNoTracking().ToListAsync(context.CancellationToken);
        await context.PublishBatch(actors.Select(ActorService.ToEvent), context.CancellationToken);
    }
}
