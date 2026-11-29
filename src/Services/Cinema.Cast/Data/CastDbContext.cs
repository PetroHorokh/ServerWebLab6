using Microsoft.EntityFrameworkCore;

namespace Cinema.Cast.Data;

internal sealed class CastDbContext(DbContextOptions<CastDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();

    public DbSet<MovieReplica> Movies => Set<MovieReplica>();

    public DbSet<ActorReplica> Actors => Set<ActorReplica>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovieReplica>(movie =>
        {
            movie.ToTable("Movies");
            movie.HasKey(m => m.Id);
            movie.Property(m => m.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<ActorReplica>(actor =>
        {
            actor.ToTable("Actors");
            actor.HasKey(a => a.Id);
            actor.Property(a => a.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<Role>(role =>
        {
            role.ToTable("MovieActors");
            role.HasKey(r => new { r.MovieId, r.ActorId });
            role.HasOne(r => r.Movie)
                .WithMany()
                .HasForeignKey(r => r.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
            role.HasOne(r => r.Actor)
                .WithMany()
                .HasForeignKey(r => r.ActorId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
