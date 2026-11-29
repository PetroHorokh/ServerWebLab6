using Cinema.ServiceDefaults;

namespace Cinema.Movies.Data;

internal static class MovieSeeder
{
    public static async Task SeedAsync(IServiceProvider services, bool isNewDatabase)
    {
        if (!isNewDatabase)
        {
            return;
        }

        var db = services.GetRequiredService<MoviesDbContext>();
        var now = DateTime.UtcNow;

        db.Movies.AddRange(SampleCatalog.Movies.Select(m => new Movie
        {
            Id = m.Id,
            Title = m.Title,
            Genre = m.Genre,
            ReleaseYear = m.ReleaseYear,
            DurationMinutes = m.DurationMinutes,
            Director = m.Director,
            Rating = m.Rating,
            Description = m.Description,
            CreatedBy = SampleCatalog.AdminId,
            CreatedDateTime = now,
        }));

        await db.SaveChangesAsync();
    }
}
