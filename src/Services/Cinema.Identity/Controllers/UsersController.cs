using Cinema.Identity.Models;
using Cinema.Identity.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Identity.Controllers;

/// <summary>
/// Registered accounts. Every endpoint requires the Admin role. An admin can't change their own role,
/// lock or delete themselves, so at least one admin always remains.
/// </summary>
/// <remarks>Role changes, locks and deletions are published as events; the Chat service applies them at once, other services when the user's token expires.</remarks>
[Route("api/users")]
[Authorize(Roles = AppRoles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class UsersController(IUserService userService) : ApiControllerBase
{
    /// <summary>Lists all users with their role, lock state and chat message count.</summary>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">All users.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserViewModel>>> GetAll(CancellationToken cancellationToken) =>
        await userService.GetAllAsync(cancellationToken);

    /// <summary>Returns one user.</summary>
    /// <param name="id">The user's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The user.</response>
    /// <response code="404">No user has this ID.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(id, cancellationToken);
        return user is null ? NotFound() : user;
    }

    /// <summary>Adds a user with a confirmed email, the given role and an initial password.</summary>
    /// <param name="input">The user's profile, email, role (<c>Admin</c> or <c>Member</c>) and password.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="201">The user was added; the body is the new user and <c>Location</c> points to it.</response>
    /// <response code="400">The input is invalid or the email is already taken.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserViewModel>> Create(UserCreateModel input, CancellationToken cancellationToken)
    {
        var result = await userService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            return ServiceError(result.Status, result.Error);
        }

        var user = await userService.GetByIdAsync(result.Value, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, user);
    }

    /// <summary>Updates a user's profile, email and role. The password can't be changed here.</summary>
    /// <param name="id">The user's ID.</param>
    /// <param name="input">The user's new profile, email and role.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The user was updated.</response>
    /// <response code="400">The input is invalid, the email is taken, or an admin tried to change their own role.</response>
    /// <response code="404">No user has this ID.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(Guid id, UserUpdateModel input, CancellationToken cancellationToken)
    {
        input.Id = id;
        return NoContentOrError(await userService.UpdateAsync(input, cancellationToken));
    }

    /// <summary>Deletes a user with their profile, role and chat messages.</summary>
    /// <param name="id">The user's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The user was deleted.</response>
    /// <response code="400">An admin tried to delete their own account.</response>
    /// <response code="404">No user has this ID.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        NoContentOrError(await userService.DeleteAsync(id, cancellationToken));

    /// <summary>Locks a user: they can't log in until unlocked, and they can no longer post in the chat.</summary>
    /// <param name="id">The user's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The user was locked.</response>
    /// <response code="400">An admin tried to lock their own account.</response>
    /// <response code="404">No user has this ID.</response>
    [HttpPost("{id:guid}/lock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Lock(Guid id, CancellationToken cancellationToken) =>
        NoContentOrError(await userService.SetLockedAsync(id, locked: true, cancellationToken));

    /// <summary>Unlocks a user and resets their failed login count.</summary>
    /// <param name="id">The user's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The user was unlocked.</response>
    /// <response code="400">An admin tried to unlock their own account.</response>
    /// <response code="404">No user has this ID.</response>
    [HttpPost("{id:guid}/unlock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Unlock(Guid id, CancellationToken cancellationToken) =>
        NoContentOrError(await userService.SetLockedAsync(id, locked: false, cancellationToken));
}
