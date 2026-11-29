using Cinema.Contracts;
using Cinema.Movies.Data;
using Cinema.Movies.Models;
using Cinema.ServiceDefaults;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Movies.Services;

public interface IMovieService
{
    Task<List<MovieViewModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<MovieSummaryViewModel>> GetSummariesAsync(CancellationToken cancellationToken = default);

    Task<MovieDetailsViewModel?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<Guid>> CreateAsync(MovieCreateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(MovieUpdateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

internal sealed class MovieService(
    MoviesDbContext db,
    AuditStamper auditStamper,
    IPublishEndpoint publishEndpoint) : IMovieService
{
    public async Task<List<MovieViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var movies = await db.Movies.AsNoTracking()
            .Include(m => m.Cast)
            .AsSplitQuery()
            .OrderBy(m => m.Title)
            .ThenBy(m => m.ReleaseYear)
            .ToListAsync(cancellationToken);

        return movies.Select(movie => Fill(new MovieViewModel(), movie)).ToList();
    }

    public Task<List<MovieSummaryViewModel>> GetSummariesAsync(CancellationToken cancellationToken = default) =>
        db.Movies.AsNoTracking()
            .OrderBy(m => m.Title)
            .ThenBy(m => m.ReleaseYear)
            .Select(m => new MovieSummaryViewModel { Id = m.Id, Title = m.Title, ReleaseYear = m.ReleaseYear })
            .ToListAsync(cancellationToken);

    public async Task<MovieDetailsViewModel?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var movie = await db.Movies.AsNoTracking()
            .Include(m => m.Cast)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (movie is null)
        {
            return null;
        }

        var details = Fill(new MovieDetailsViewModel(), movie);
        details.Cast = OrderCast(movie.Cast)
            .Select(c => new CastMemberViewModel
            {
                ActorId = c.ActorId,
                ActorFirstName = c.ActorFirstName,
                ActorLastName = c.ActorLastName,
                CharacterName = c.CharacterName,
                IsLeadRole = c.IsLeadRole,
                BillingOrder = c.BillingOrder,
            })
            .ToList();
        return details;
    }

    public async Task<ServiceResult<Guid>> CreateAsync(MovieCreateModel model, CancellationToken cancellationToken = default)
    {
        var movie = auditStamper.StampCreated(Apply(model, new Movie()));
        db.Movies.Add(movie);
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(ToEvent(movie), CancellationToken.None);
        return ServiceResult<Guid>.Success(movie.Id);
    }

    public async Task<ServiceResult> UpdateAsync(MovieUpdateModel model, CancellationToken cancellationToken = default)
    {
        var movie = await db.Movies.FirstOrDefaultAsync(m => m.Id == model.Id, cancellationToken);
        if (movie is null)
        {
            return ServiceResult.NotFound();
        }

        auditStamper.StampModified(Apply(model, movie));
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(ToEvent(movie), CancellationToken.None);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var movie = await db.Movies.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (movie is null)
        {
            return ServiceResult.NotFound();
        }

        db.Movies.Remove(movie);
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(new MovieDeleted(id), CancellationToken.None);
        return ServiceResult.Success();
    }

    public static MovieChanged ToEvent(Movie movie) => new(movie.Id, movie.Title, movie.ReleaseYear);

    private static Movie Apply(MovieCreateModel model, Movie movie)
    {
        movie.Title = model.Title.Trim();
        movie.Genre = model.Genre.Trim();
        movie.ReleaseYear = model.ReleaseYear!.Value;
        movie.DurationMinutes = model.DurationMinutes!.Value;
        movie.Director = string.IsNullOrWhiteSpace(model.Director) ? null : model.Director.Trim();
        movie.Rating = model.Rating;
        movie.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        return movie;
    }

    private static TModel Fill<TModel>(TModel model, Movie movie)
        where TModel : MovieViewModel
    {
        model.Id = movie.Id;
        model.Title = movie.Title;
        model.Genre = movie.Genre;
        model.ReleaseYear = movie.ReleaseYear;
        model.DurationMinutes = movie.DurationMinutes;
        model.Director = movie.Director;
        model.Rating = movie.Rating;
        model.Description = movie.Description;
        model.Actors = OrderCast(movie.Cast)
            .Select(c => new ActorSummaryViewModel { Id = c.ActorId, FirstName = c.ActorFirstName, LastName = c.ActorLastName })
            .ToList();
        return model;
    }

    private static IEnumerable<CastMember> OrderCast(IEnumerable<CastMember> cast) =>
        cast.OrderByDescending(c => c.IsLeadRole)
            .ThenBy(c => c.BillingOrder ?? int.MaxValue)
            .ThenBy(c => c.ActorLastName);
}
