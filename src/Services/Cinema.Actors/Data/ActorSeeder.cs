using Cinema.ServiceDefaults;

namespace Cinema.Actors.Data;

internal static class ActorSeeder
{
    public static async Task SeedAsync(IServiceProvider services, bool isNewDatabase)
    {
        if (!isNewDatabase)
        {
            return;
        }

        var db = services.GetRequiredService<ActorsDbContext>();
        var now = DateTime.UtcNow;

        db.Actors.AddRange(SampleCatalog.Actors.Select(a => new Actor
        {
            Id = a.Id,
            FirstName = a.FirstName,
            LastName = a.LastName,
            DateOfBirth = a.DateOfBirth,
            Nationality = a.Nationality,
            Biography = a.Biography,
            CreatedBy = SampleCatalog.AdminId,
            CreatedDateTime = now,
        }));

        await db.SaveChangesAsync();
    }
}
