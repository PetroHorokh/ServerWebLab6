using Cinema.Contracts;
using Cinema.Identity.Data;
using Cinema.Identity.Models;
using Cinema.ServiceDefaults;
using MassTransit;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Identity.Services;

public interface IUserService
{
    Task<List<UserViewModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<UserViewModel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<Guid>> CreateAsync(UserCreateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(UserUpdateModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult> SetLockedAsync(Guid id, bool locked, CancellationToken cancellationToken = default);
}

internal sealed class UserService(
    UserManager<ApplicationUser> userManager,
    IdentityDb db,
    UserDirectory directory,
    ICurrentUserService currentUser,
    AuditStamper auditStamper,
    IPublishEndpoint publishEndpoint) : IUserService
{
    public async Task<List<UserViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var users = await db.Users.AsNoTracking().Include(u => u.Profile).OrderBy(u => u.Email).ToListAsync(cancellationToken);
        var roles = await directory.GetPrimaryRolesAsync(cancellationToken);
        return users.Select(u => ToViewModel(u, roles.GetValueOrDefault(u.Id, string.Empty))).ToList();
    }

    public async Task<UserViewModel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking().Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        return user is null ? null : ToViewModel(user, await directory.GetPrimaryRoleAsync(id, cancellationToken));
    }

    public async Task<ServiceResult<Guid>> CreateAsync(UserCreateModel model, CancellationToken cancellationToken = default)
    {
        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
        };
        user.Profile = auditStamper.StampCreated(Apply(model, new UserIdentity { UserId = user.Id }));

        var created = await userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            return ServiceResult<Guid>.Invalid(created.ErrorMessage());
        }

        var roleAdded = await userManager.AddToRoleAsync(user, model.Role);
        if (!roleAdded.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return ServiceResult<Guid>.Invalid(roleAdded.ErrorMessage());
        }

        await PublishChangedAsync(user.Id);
        return ServiceResult<Guid>.Success(user.Id);
    }

    public async Task<ServiceResult> UpdateAsync(UserUpdateModel model, CancellationToken cancellationToken = default)
    {
        var user = await userManager.Users.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == model.Id, cancellationToken);
        if (user is null)
        {
            return ServiceResult.NotFound();
        }

        var isSelf = user.Id == currentUser.UserId;
        var currentRole = await directory.GetPrimaryRoleAsync(user.Id, cancellationToken);
        if (isSelf && model.Role != currentRole)
        {
            return ServiceResult.Invalid("You can't change your own role. Ask another admin to do it.");
        }

        var email = model.Email.Trim();
        var emailChanged = !string.Equals(user.Email, email, StringComparison.Ordinal);
        if (emailChanged)
        {
            var owner = await userManager.FindByEmailAsync(email);
            if (owner is not null && owner.Id != user.Id)
            {
                return ServiceResult.Invalid($"Email '{email}' is already taken.");
            }
        }

        if (user.Profile is null)
        {
            user.Profile = auditStamper.StampCreated(Apply(model, new UserIdentity { UserId = user.Id }));
        }
        else
        {
            auditStamper.StampModified(Apply(model, user.Profile));
        }

        await db.SaveChangesAsync(cancellationToken);

        if (emailChanged)
        {
            var emailSet = await userManager.SetEmailAsync(user, email);
            if (!emailSet.Succeeded)
            {
                return ServiceResult.Invalid(emailSet.ErrorMessage());
            }

            var userNameSet = await userManager.SetUserNameAsync(user, email);
            if (!userNameSet.Succeeded)
            {
                return ServiceResult.Invalid(userNameSet.ErrorMessage());
            }
        }

        if (model.Role != currentRole)
        {
            if (currentRole.Length > 0)
            {
                await userManager.RemoveFromRoleAsync(user, currentRole);
            }

            await userManager.AddToRoleAsync(user, model.Role);
            await userManager.UpdateSecurityStampAsync(user);
        }

        await PublishChangedAsync(user.Id);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return ServiceResult.NotFound();
        }

        if (user.Id == currentUser.UserId)
        {
            return ServiceResult.Invalid("You can't delete your own account.");
        }

        var deleted = await userManager.DeleteAsync(user);
        if (!deleted.Succeeded)
        {
            return ServiceResult.Invalid(deleted.ErrorMessage());
        }

        await publishEndpoint.Publish(new UserDeleted(id), CancellationToken.None);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetLockedAsync(Guid id, bool locked, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return ServiceResult.NotFound();
        }

        if (user.Id == currentUser.UserId)
        {
            return ServiceResult.Invalid("You can't lock or unlock your own account.");
        }

        if (locked)
        {
            var enabled = await userManager.SetLockoutEnabledAsync(user, true);
            var lockedOut = enabled.Succeeded
                ? await userManager.SetLockoutEndDateAsync(user, AccountLockout.LockedByAdminUntil)
                : enabled;
            if (!lockedOut.Succeeded)
            {
                return ServiceResult.Invalid(lockedOut.ErrorMessage());
            }

            await userManager.UpdateSecurityStampAsync(user);
        }
        else
        {
            var unlocked = await userManager.SetLockoutEndDateAsync(user, null);
            if (!unlocked.Succeeded)
            {
                return ServiceResult.Invalid(unlocked.ErrorMessage());
            }

            await userManager.ResetAccessFailedCountAsync(user);
        }

        await PublishChangedAsync(user.Id);
        return ServiceResult.Success();
    }

    private async Task PublishChangedAsync(Guid userId)
    {
        if (await directory.GetChangedEventAsync(userId, CancellationToken.None) is { } changed)
        {
            await publishEndpoint.Publish(changed, CancellationToken.None);
        }
    }

    private static UserIdentity Apply(UserModelBase model, UserIdentity profile)
    {
        profile.DisplayName = model.DisplayName.Trim();
        profile.FirstName = model.FirstName.Trim();
        profile.LastName = model.LastName.Trim();
        profile.DateOfBirth = model.DateOfBirth;
        return profile;
    }

    private static UserViewModel ToViewModel(ApplicationUser user, string role) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        DisplayName = UserDirectory.DisplayNameOf(user),
        FirstName = user.Profile?.FirstName ?? string.Empty,
        LastName = user.Profile?.LastName ?? string.Empty,
        DateOfBirth = user.Profile?.DateOfBirth,
        Role = role,
        RegisteredDateTime = user.Profile is { } profile ? DateTime.SpecifyKind(profile.CreatedDateTime, DateTimeKind.Utc) : null,
        LockoutEnd = user.LockoutEnd,
        MessageCount = user.Profile?.ChatMessageCount ?? 0,
    };
}
