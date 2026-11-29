using Cinema.Actors.Data;
using Cinema.Actors.Models;
using Cinema.Contracts;
using Cinema.ServiceDefaults;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Actors.Services;

public interface IActorService
{
    Task<List<ActorViewModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<ActorSummaryViewModel>> GetSummariesAsync(CancellationToken cancellationToken = default);

    Task<ActorViewModel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<Guid>> CreateAsync(ActorCreateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(ActorUpdateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

internal sealed class ActorService(
    ActorsDbContext db,
    AuditStamper auditStamper,
    IPublishEndpoint publishEndpoint) : IActorService
{
    public async Task<List<ActorViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var actors = await db.Actors.AsNoTracking()
            .Include(a => a.Movies)
            .AsSplitQuery()
            .OrderBy(a => a.LastName)
            .ThenBy(a => a.FirstName)
            .ToListAsync(cancellationToken);

        return actors.Select(ToViewModel).ToList();
    }

    public Task<List<ActorSummaryViewModel>> GetSummariesAsync(CancellationToken cancellationToken = default) =>
        db.Actors.AsNoTracking()
            .OrderBy(a => a.LastName)
            .ThenBy(a => a.FirstName)
            .Select(a => new ActorSummaryViewModel { Id = a.Id, FirstName = a.FirstName, LastName = a.LastName })
            .ToListAsync(cancellationToken);

    public async Task<ActorViewModel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var actor = await db.Actors.AsNoTracking()
            .Include(a => a.Movies)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        return actor is null ? null : ToViewModel(actor);
    }

    public async Task<ServiceResult<Guid>> CreateAsync(ActorCreateModel model, CancellationToken cancellationToken = default)
    {
        var actor = auditStamper.StampCreated(Apply(model, new Actor()));
        db.Actors.Add(actor);
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(ToEvent(actor), CancellationToken.None);
        return ServiceResult<Guid>.Success(actor.Id);
    }

    public async Task<ServiceResult> UpdateAsync(ActorUpdateModel model, CancellationToken cancellationToken = default)
    {
        var actor = await db.Actors.FirstOrDefaultAsync(a => a.Id == model.Id, cancellationToken);
        if (actor is null)
        {
            return ServiceResult.NotFound();
        }

        auditStamper.StampModified(Apply(model, actor));
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(ToEvent(actor), CancellationToken.None);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var actor = await db.Actors.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (actor is null)
        {
            return ServiceResult.NotFound();
        }

        db.Actors.Remove(actor);
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(new ActorDeleted(id), CancellationToken.None);
        return ServiceResult.Success();
    }

    public static ActorChanged ToEvent(Actor actor) => new(actor.Id, actor.FirstName, actor.LastName);

    private static Actor Apply(ActorCreateModel model, Actor actor)
    {
        actor.FirstName = model.FirstName.Trim();
        actor.LastName = model.LastName.Trim();
        actor.DateOfBirth = model.DateOfBirth;
        actor.Nationality = string.IsNullOrWhiteSpace(model.Nationality) ? null : model.Nationality.Trim();
        actor.Biography = string.IsNullOrWhiteSpace(model.Biography) ? null : model.Biography.Trim();
        return actor;
    }

    private static ActorViewModel ToViewModel(Actor actor) => new()
    {
        Id = actor.Id,
        FirstName = actor.FirstName,
        LastName = actor.LastName,
        DateOfBirth = actor.DateOfBirth,
        Nationality = actor.Nationality,
        Biography = actor.Biography,
        Movies = actor.Movies
            .OrderBy(m => m.MovieReleaseYear)
            .ThenBy(m => m.MovieTitle)
            .Select(m => new MovieSummaryViewModel { Id = m.MovieId, Title = m.MovieTitle, ReleaseYear = m.MovieReleaseYear })
            .ToList(),
    };
}
