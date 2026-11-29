using Cinema.Actors.Models;
using Cinema.Actors.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Actors.Controllers;

/// <summary>
/// Actors and the movies they play in. Every endpoint requires the Admin role.
/// Each actor's movie list comes from the Cast service as events.
/// </summary>
[Route("api/actors")]
[Authorize(Roles = AppRoles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class ActorsController(IActorService actorService) : ApiControllerBase
{
    /// <summary>Lists all actors with the movies they play in.</summary>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">All actors, sorted by last and first name.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ActorViewModel>>> GetAll(CancellationToken cancellationToken) =>
        await actorService.GetAllAsync(cancellationToken);

    /// <summary>Lists every actor's ID and name, for pickers such as a role's actor.</summary>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The ID and name of every actor.</response>
    [HttpGet("summaries")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ActorSummaryViewModel>>> GetSummaries(CancellationToken cancellationToken) =>
        await actorService.GetSummariesAsync(cancellationToken);

    /// <summary>Returns one actor with the movies they play in.</summary>
    /// <param name="id">The actor's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The actor.</response>
    /// <response code="404">No actor has this ID.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ActorViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var actor = await actorService.GetByIdAsync(id, cancellationToken);
        return actor is null ? NotFound() : actor;
    }

    /// <summary>Adds an actor.</summary>
    /// <remarks>Cast the actor in movies afterwards with <c>POST /api/movie-actors</c> (Cast service).</remarks>
    /// <param name="input">The actor's details.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="201">The actor was added; the body is the new actor and <c>Location</c> points to it.</response>
    /// <response code="400">The input is invalid.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ActorViewModel>> Create(ActorCreateModel input, CancellationToken cancellationToken)
    {
        var result = await actorService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            return ServiceError(result.Status, result.Error);
        }

        var actor = await actorService.GetByIdAsync(result.Value, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, actor);
    }

    /// <summary>Updates an actor's details.</summary>
    /// <remarks>The new name reaches the Cast service through an <c>ActorChanged</c> event, and from there every movie's cast.</remarks>
    /// <param name="id">The actor's ID.</param>
    /// <param name="input">The actor's new details.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The actor was updated.</response>
    /// <response code="400">The input is invalid.</response>
    /// <response code="404">No actor has this ID.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(Guid id, ActorUpdateModel input, CancellationToken cancellationToken)
    {
        input.Id = id;
        return NoContentOrError(await actorService.UpdateAsync(input, cancellationToken));
    }

    /// <summary>Deletes an actor.</summary>
    /// <remarks>An <c>ActorDeleted</c> event makes the Cast service remove all of the actor's roles.</remarks>
    /// <param name="id">The actor's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The actor was deleted.</response>
    /// <response code="404">No actor has this ID.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        NoContentOrError(await actorService.DeleteAsync(id, cancellationToken));
}
