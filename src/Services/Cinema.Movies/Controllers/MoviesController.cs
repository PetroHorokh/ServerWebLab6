using Cinema.Movies.Models;
using Cinema.Movies.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Movies.Controllers;

/// <summary>
/// Movies. Anyone, including guests, can read them; adding, editing and deleting requires the Admin role.
/// Each movie lists its actors and cast, which the Cast service manages and sends to this service as events.
/// </summary>
[Route("api/movies")]
[Authorize(Roles = AppRoles.Admin)]
public class MoviesController(IMovieService movieService) : ApiControllerBase
{
    /// <summary>Lists all movies with their actors.</summary>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">All movies, sorted by title and release year.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MovieViewModel>>> GetAll(CancellationToken cancellationToken) =>
        await movieService.GetAllAsync(cancellationToken);

    /// <summary>Lists every movie's ID, title and release year, for pickers such as a role's movie.</summary>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The ID, title and release year of every movie.</response>
    [HttpGet("summaries")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MovieSummaryViewModel>>> GetSummaries(CancellationToken cancellationToken) =>
        await movieService.GetSummariesAsync(cancellationToken);

    /// <summary>Returns one movie with its full cast: character names, lead roles and billing order.</summary>
    /// <remarks>The movie's chat is available from <c>GET /api/chat/movies/{movieId}/messages</c>.</remarks>
    /// <param name="id">The movie's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The movie and its cast.</response>
    /// <response code="404">No movie has this ID.</response>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MovieDetailsViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var movie = await movieService.GetDetailsAsync(id, cancellationToken);
        return movie is null ? NotFound() : movie;
    }

    /// <summary>Adds a movie. Requires the Admin role.</summary>
    /// <remarks>Add the movie's actors afterwards with <c>POST /api/movie-actors</c> (Cast service).</remarks>
    /// <param name="input">The movie's details.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="201">The movie was added; the body is the new movie and <c>Location</c> points to it.</response>
    /// <response code="400">The input is invalid.</response>
    /// <response code="401">The request has no valid access token.</response>
    /// <response code="403">The signed-in user isn't an admin.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MovieDetailsViewModel>> Create(MovieCreateModel input, CancellationToken cancellationToken)
    {
        var result = await movieService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            return ServiceError(result.Status, result.Error);
        }

        var movie = await movieService.GetDetailsAsync(result.Value, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, movie);
    }

    /// <summary>Updates a movie's details. Requires the Admin role.</summary>
    /// <remarks>The new title and year reach the Cast and Chat services through a <c>MovieChanged</c> event.</remarks>
    /// <param name="id">The movie's ID.</param>
    /// <param name="input">The movie's new details.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The movie was updated.</response>
    /// <response code="400">The input is invalid.</response>
    /// <response code="401">The request has no valid access token.</response>
    /// <response code="403">The signed-in user isn't an admin.</response>
    /// <response code="404">No movie has this ID.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(Guid id, MovieUpdateModel input, CancellationToken cancellationToken)
    {
        input.Id = id;
        return NoContentOrError(await movieService.UpdateAsync(input, cancellationToken));
    }

    /// <summary>Deletes a movie. Requires the Admin role.</summary>
    /// <remarks>
    /// A <c>MovieDeleted</c> event makes the Cast service remove the movie's roles and the Chat service remove its chat.
    /// </remarks>
    /// <param name="id">The movie's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The movie was deleted.</response>
    /// <response code="401">The request has no valid access token.</response>
    /// <response code="403">The signed-in user isn't an admin.</response>
    /// <response code="404">No movie has this ID.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        NoContentOrError(await movieService.DeleteAsync(id, cancellationToken));
}
