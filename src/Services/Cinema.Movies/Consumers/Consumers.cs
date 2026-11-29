using Cinema.Contracts;
using Cinema.Movies.Data;
using Cinema.Movies.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Movies.Consumers;

internal sealed class RoleChangedConsumer(MoviesDbContext db) : IConsumer<RoleChanged>
{
    public async Task Consume(ConsumeContext<RoleChanged> context)
    {
        var role = context.Message;
        if (!await db.Movies.AnyAsync(m => m.Id == role.MovieId, context.CancellationToken))
        {
            return;
        }

        var member = await db.Cast.FindAsync([role.MovieId, role.ActorId], context.CancellationToken);
        if (member is null)
        {
            member = new CastMember { MovieId = role.MovieId, ActorId = role.ActorId };
            db.Cast.Add(member);
        }

        member.ActorFirstName = role.ActorFirstName;
        member.ActorLastName = role.ActorLastName;
        member.CharacterName = role.CharacterName;
        member.IsLeadRole = role.IsLeadRole;
        member.BillingOrder = role.BillingOrder;
        await db.SaveChangesAsync(context.CancellationToken);
    }
}

internal sealed class RoleDeletedConsumer(MoviesDbContext db) : IConsumer<RoleDeleted>
{
    public Task Consume(ConsumeContext<RoleDeleted> context) =>
        db.Cast
            .Where(c => c.MovieId == context.Message.MovieId && c.ActorId == context.Message.ActorId)
            .ExecuteDeleteAsync(context.CancellationToken);
}

internal sealed class SyncRequestedConsumer(MoviesDbContext db) : IConsumer<SyncRequested>
{
    public async Task Consume(ConsumeContext<SyncRequested> context)
    {
        var movies = await db.Movies.AsNoTracking().ToListAsync(context.CancellationToken);
        await context.PublishBatch(movies.Select(MovieService.ToEvent), context.CancellationToken);
    }
}
