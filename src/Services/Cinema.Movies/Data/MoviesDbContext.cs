using Microsoft.EntityFrameworkCore;

namespace Cinema.Movies.Data;

internal sealed class MoviesDbContext(DbContextOptions<MoviesDbContext> options) : DbContext(options)
{
    public DbSet<Movie> Movies => Set<Movie>();

    public DbSet<CastMember> Cast => Set<CastMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Movie>(movie =>
        {
            movie.ToTable("Movies");
            movie.HasKey(m => m.Id);
            movie.HasIndex(m => m.Title);
        });

        modelBuilder.Entity<CastMember>(member =>
        {
            member.ToTable("MovieCast");
            member.HasKey(c => new { c.MovieId, c.ActorId });
            member.HasOne<Movie>()
                .WithMany(m => m.Cast)
                .HasForeignKey(c => c.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
            member.HasIndex(c => c.ActorId);
        });
    }
}
