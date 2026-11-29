using Cinema.ServiceDefaults;

namespace Cinema.Cast.Data;

internal static class CastSeeder
{
    public static async Task SeedAsync(IServiceProvider services, bool isNewDatabase)
    {
        if (!isNewDatabase)
        {
            return;
        }

        var db = services.GetRequiredService<CastDbContext>();
        var now = DateTime.UtcNow;

        db.Movies.AddRange(SampleCatalog.Movies.Select(m => new MovieReplica { Id = m.Id, Title = m.Title, ReleaseYear = m.ReleaseYear }));
        db.Actors.AddRange(SampleCatalog.Actors.Select(a => new ActorReplica { Id = a.Id, FirstName = a.FirstName, LastName = a.LastName }));
        db.Roles.AddRange(SampleCatalog.Roles.Select(r => new Role
        {
            MovieId = r.MovieId,
            ActorId = r.ActorId,
            CharacterName = r.CharacterName,
            IsLeadRole = r.IsLeadRole,
            BillingOrder = r.BillingOrder,
            CreatedBy = SampleCatalog.AdminId,
            CreatedDateTime = now,
        }));

        await db.SaveChangesAsync();
    }
}
