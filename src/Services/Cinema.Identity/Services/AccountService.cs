using Cinema.Identity.Data;
using Cinema.Identity.Models;
using Cinema.ServiceDefaults;
using MassTransit;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Identity.Services;

public interface IAccountService
{
    Task<ServiceResult<TokenResponse>> RegisterAsync(RegisterModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult<TokenResponse>> LoginAsync(LoginModel model, CancellationToken cancellationToken = default);

    Task<CurrentUserResponse?> GetCurrentAsync(CancellationToken cancellationToken = default);
}

internal sealed class AccountService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentityDb db,
    UserDirectory directory,
    TokenService tokenService,
    ICurrentUserService currentUser,
    AuditStamper auditStamper,
    IPublishEndpoint publishEndpoint) : IAccountService
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    public async Task<ServiceResult<TokenResponse>> RegisterAsync(RegisterModel model, CancellationToken cancellationToken = default)
    {
        var email = model.Email.Trim();
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email };
        user.Profile = auditStamper.StampCreated(
            new UserIdentity
            {
                UserId = user.Id,
                DisplayName = model.DisplayName.Trim(),
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                DateOfBirth = model.DateOfBirth,
            },
            user.Id);

        var created = await userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            return ServiceResult<TokenResponse>.Invalid(created.ErrorMessage());
        }

        var roleAdded = await userManager.AddToRoleAsync(user, AppRoles.Member);
        if (!roleAdded.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return ServiceResult<TokenResponse>.Invalid(roleAdded.ErrorMessage());
        }

        if (await directory.GetChangedEventAsync(user.Id, CancellationToken.None) is { } changed)
        {
            await publishEndpoint.Publish(changed, CancellationToken.None);
        }

        return ServiceResult<TokenResponse>.Success(tokenService.Create(user, AppRoles.Member));
    }

    public async Task<ServiceResult<TokenResponse>> LoginAsync(LoginModel model, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = userManager.NormalizeEmail(model.Email.Trim());
        var user = await userManager.Users.Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (user is null)
        {
            return ServiceResult<TokenResponse>.Invalid(InvalidCredentialsMessage);
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var role = await directory.GetPrimaryRoleAsync(user.Id, cancellationToken);
            return ServiceResult<TokenResponse>.Success(tokenService.Create(user, role));
        }

        if (!result.IsLockedOut)
        {
            return ServiceResult<TokenResponse>.Invalid(InvalidCredentialsMessage);
        }

        return ServiceResult<TokenResponse>.Invalid(AccountLockout.IsLockedByAdmin(user.LockoutEnd)
            ? "This account has been locked by an administrator."
            : "Too many failed attempts. Try again in a few minutes.");
    }

    public async Task<CurrentUserResponse?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId;
        var user = await db.Users.AsNoTracking().Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null
            ? null
            : TokenService.ToCurrentUser(user, await directory.GetPrimaryRoleAsync(userId, cancellationToken));
    }
}
