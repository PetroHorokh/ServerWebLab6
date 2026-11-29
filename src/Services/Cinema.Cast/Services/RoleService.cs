using Cinema.Cast.Data;
using Cinema.Cast.Models;
using Cinema.Contracts;
using Cinema.ServiceDefaults;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Cast.Services;

public interface IRoleService
{
    Task<List<MovieActorViewModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<MovieActorViewModel?> GetAsync(Guid movieId, Guid actorId, CancellationToken cancellationToken = default);

    Task<ServiceResult> CreateAsync(MovieActorCreateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(MovieActorUpdateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid movieId, Guid actorId, CancellationToken cancellationToken = default);
}

internal sealed class RoleService(
    CastDbContext db,
    AuditStamper auditStamper,
    IPublishEndpoint publishEndpoint) : IRoleService
{
    public async Task<List<MovieActorViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var roles = await WithDetails(db.Roles.AsNoTracking())
            .OrderBy(r => r.Movie.Title)
            .ThenBy(r => r.BillingOrder == null)
            .ThenBy(r => r.BillingOrder)
            .ThenBy(r => r.Actor.LastName)
            .ToListAsync(cancellationToken);

        return roles.Select(ToViewModel).ToList();
    }

    public async Task<MovieActorViewModel?> GetAsync(Guid movieId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var role = await FindAsync(movieId, actorId, cancellationToken);
        return role is null ? null : ToViewModel(role);
    }

    public async Task<ServiceResult> CreateAsync(MovieActorCreateModel model, CancellationToken cancellationToken = default)
    {
        if (model.MovieId is not { } movieId || model.ActorId is not { } actorId)
        {
            return ServiceResult.Invalid("Select both a movie and an actor.");
        }

        if (!await db.Movies.AnyAsync(m => m.Id == movieId, cancellationToken))
        {
            return ServiceResult.Invalid("The selected movie no longer exists. Reload the page and try again.");
        }

        if (!await db.Actors.AnyAsync(a => a.Id == actorId, cancellationToken))
        {
            return ServiceResult.Invalid("The selected actor no longer exists. Reload the page and try again.");
        }

        if (await db.Roles.AnyAsync(r => r.MovieId == movieId && r.ActorId == actorId, cancellationToken))
        {
            return ServiceResult.Invalid("This actor already has a role in the selected movie. Edit that role instead.");
        }

        var role = auditStamper.StampCreated(Apply(model, new Role { MovieId = movieId, ActorId = actorId }));
        db.Roles.Add(role);
        await db.SaveChangesAsync(cancellationToken);

        await PublishChangedAsync(movieId, actorId);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(MovieActorUpdateModel model, CancellationToken cancellationToken = default)
    {
        if (model.MovieId is not { } movieId || model.ActorId is not { } actorId)
        {
            return ServiceResult.NotFound();
        }

        var role = await db.Roles.FirstOrDefaultAsync(r => r.MovieId == movieId && r.ActorId == actorId, cancellationToken);
        if (role is null)
        {
            return ServiceResult.NotFound();
        }

        auditStamper.StampModified(Apply(model, role));
        await db.SaveChangesAsync(cancellationToken);

        await PublishChangedAsync(movieId, actorId);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(Guid movieId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var deleted = await db.Roles
            .Where(r => r.MovieId == movieId && r.ActorId == actorId)
            .ExecuteDeleteAsync(cancellationToken);

        if (deleted == 0)
        {
            return ServiceResult.NotFound();
        }

        await publishEndpoint.Publish(new RoleDeleted(movieId, actorId), CancellationToken.None);
        return ServiceResult.Success();
    }

    public static IQueryable<Role> WithDetails(IQueryable<Role> roles) =>
        roles.Include(r => r.Movie).Include(r => r.Actor);

    public static RoleChanged ToEvent(Role role) => new(
        role.MovieId,
        role.ActorId,
        role.Movie.Title,
        role.Movie.ReleaseYear,
        role.Actor.FirstName,
        role.Actor.LastName,
        role.CharacterName,
        role.IsLeadRole,
        role.BillingOrder);

    private async Task PublishChangedAsync(Guid movieId, Guid actorId)
    {
        var role = await FindAsync(movieId, actorId, CancellationToken.None);
        if (role is not null)
        {
            await publishEndpoint.Publish(ToEvent(role), CancellationToken.None);
        }
    }

    private Task<Role?> FindAsync(Guid movieId, Guid actorId, CancellationToken cancellationToken) =>
        WithDetails(db.Roles.AsNoTracking())
            .FirstOrDefaultAsync(r => r.MovieId == movieId && r.ActorId == actorId, cancellationToken);

    private static Role Apply(MovieActorCreateModel model, Role role)
    {
        role.CharacterName = string.IsNullOrWhiteSpace(model.CharacterName) ? null : model.CharacterName.Trim();
        role.IsLeadRole = model.IsLeadRole;
        role.BillingOrder = model.BillingOrder;
        return role;
    }

    private static MovieActorViewModel ToViewModel(Role role) => new()
    {
        MovieId = role.MovieId,
        MovieTitle = role.Movie.Title,
        MovieReleaseYear = role.Movie.ReleaseYear,
        ActorId = role.ActorId,
        ActorFirstName = role.Actor.FirstName,
        ActorLastName = role.Actor.LastName,
        CharacterName = role.CharacterName,
        IsLeadRole = role.IsLeadRole,
        BillingOrder = role.BillingOrder,
    };
}
