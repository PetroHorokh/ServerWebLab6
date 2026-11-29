using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Identity.Data;

internal sealed class IdentityDb(DbContextOptions<IdentityDb> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<UserIdentity> Profiles => Set<UserIdentity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>().ToTable("User");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("Role");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("UserRole");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaim");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogin");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserToken");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaim");

        modelBuilder.Entity<UserIdentity>(profile =>
        {
            profile.ToTable("UserIdentity");
            profile.HasKey(p => p.Id);
            profile.HasIndex(p => p.UserId).IsUnique();
            profile.HasOne<ApplicationUser>()
                .WithOne(u => u.Profile)
                .HasForeignKey<UserIdentity>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
