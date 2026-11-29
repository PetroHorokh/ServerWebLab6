using Microsoft.EntityFrameworkCore;

namespace Cinema.Actors.Data;

internal sealed class ActorsDbContext(DbContextOptions<ActorsDbContext> options) : DbContext(options)
{
    public DbSet<Actor> Actors => Set<Actor>();

    public DbSet<FilmographyEntry> Filmography => Set<FilmographyEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Actor>(actor =>
        {
            actor.ToTable("Actors");
            actor.HasKey(a => a.Id);
            actor.HasIndex(a => new { a.LastName, a.FirstName });
        });

        modelBuilder.Entity<FilmographyEntry>(entry =>
        {
            entry.ToTable("ActorFilmography");
            entry.HasKey(f => new { f.ActorId, f.MovieId });
            entry.HasOne<Actor>()
                .WithMany(a => a.Movies)
                .HasForeignKey(f => f.ActorId)
                .OnDelete(DeleteBehavior.Cascade);
            entry.HasIndex(f => f.MovieId);
        });
    }
}
