using System.Security.Claims;
using Cinema.Contracts;
using Cinema.Identity.Data;
using Cinema.Identity.Models;
using Cinema.ServiceDefaults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Cinema.Identity.Services;

internal sealed class UserDirectory(IdentityDb db)
{
    public async Task<Dictionary<Guid, string>> GetPrimaryRolesAsync(CancellationToken cancellationToken = default)
    {
        var pairs = await db.UserRoles
            .Join(db.Roles, userRole => userRole.RoleId, role => role.Id, (userRole, role) => new { userRole.UserId, role.Name })
            .ToListAsync(cancellationToken);

        return pairs
            .GroupBy(p => p.UserId)
            .ToDictionary(g => g.Key, g => PrimaryRole(g.Select(p => p.Name ?? string.Empty)));
    }

    public async Task<string> GetPrimaryRoleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var roles = await db.UserRoles
            .Where(userRole => userRole.UserId == userId)
            .Join(db.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name ?? string.Empty)
            .ToListAsync(cancellationToken);

        return PrimaryRole(roles);
    }

    public async Task<UserChanged?> GetChangedEventAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking().Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null ? null : ToEvent(user, await GetPrimaryRoleAsync(userId, cancellationToken));
    }

    public async Task<List<UserChanged>> GetAllChangedEventsAsync(CancellationToken cancellationToken = default)
    {
        var users = await db.Users.AsNoTracking().Include(u => u.Profile).ToListAsync(cancellationToken);
        var roles = await GetPrimaryRolesAsync(cancellationToken);
        return users.Select(u => ToEvent(u, roles.GetValueOrDefault(u.Id, string.Empty))).ToList();
    }

    public static string DisplayNameOf(ApplicationUser user) => user.Profile?.DisplayName ?? user.UserName ?? string.Empty;

    public static string PrimaryRole(IEnumerable<string> roles)
    {
        var list = roles.ToList();
        if (list.Contains(AppRoles.Admin))
        {
            return AppRoles.Admin;
        }

        return list.Contains(AppRoles.Member) ? AppRoles.Member : string.Empty;
    }

    private static UserChanged ToEvent(ApplicationUser user, string role) =>
        new(user.Id, DisplayNameOf(user), role, AccountLockout.IsLockedByAdmin(user.LockoutEnd));
}

internal sealed class TokenService(IOptions<JwtOptions> jwtOptions, TimeProvider timeProvider)
{
    public TokenResponse Create(ApplicationUser user, string role)
    {
        var options = jwtOptions.Value;
        var issuedAt = timeProvider.GetUtcNow();
        var expiresAt = issuedAt.AddMinutes(options.LifetimeMinutes);
        var current = ToCurrentUser(user, role);

        var claims = new List<Claim>
        {
            new(CinemaClaimTypes.UserId, user.Id.ToString()),
            new(CinemaClaimTypes.Email, current.Email),
            new(CinemaClaimTypes.DisplayName, current.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange(current.Roles.Select(r => new Claim(CinemaClaimTypes.Role, r)));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = issuedAt.UtcDateTime,
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(options.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });

        return new TokenResponse { AccessToken = token, ExpiresAt = expiresAt, User = current };
    }

    public static CurrentUserResponse ToCurrentUser(ApplicationUser user, string role) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        DisplayName = UserDirectory.DisplayNameOf(user),
        Roles = role.Length > 0 ? [role] : [],
    };
}
