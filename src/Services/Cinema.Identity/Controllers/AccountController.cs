using Cinema.Identity.Models;
using Cinema.Identity.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Identity.Controllers;

/// <summary>
/// Registration and sign-in. Both return a JWT access token; send it as <c>Authorization: Bearer &lt;token&gt;</c>
/// to every service (in Swagger UI, paste it into Authorize). There is no logout: discard the token instead.
/// </summary>
/// <remarks>
/// A token stays valid until it expires (60 minutes by default). Role changes and locks reach the Chat service at once
/// through events, but other services trust the token's role until it expires.
/// </remarks>
[Route("api/account")]
public class AccountController(IAccountService accountService) : ApiControllerBase
{
    /// <summary>Registers a new member account and signs it in.</summary>
    /// <remarks>The new account gets the Member role. The date of birth is optional and must be between 1900 and today.</remarks>
    /// <param name="model">The new account's profile, email and password.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The account was created; the body holds its access token.</response>
    /// <response code="400">The input is invalid or the email is already taken.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TokenResponse>> Register(RegisterModel model, CancellationToken cancellationToken)
    {
        var result = await accountService.RegisterAsync(model, cancellationToken);
        return result.Succeeded ? result.Value! : ServiceError(result.Status, result.Error);
    }

    /// <summary>Signs in with email and password.</summary>
    /// <remarks>After 5 failed attempts the account is locked for 5 minutes.</remarks>
    /// <param name="model">The credentials.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">Signed in; the body holds the access token.</response>
    /// <response code="400">The input is invalid.</response>
    /// <response code="401">Wrong email or password, too many failed attempts, or the account is locked by an administrator.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> Login(LoginModel model, CancellationToken cancellationToken)
    {
        var result = await accountService.LoginAsync(model, cancellationToken);
        return result.Succeeded
            ? result.Value!
            : Problem(detail: result.Error, statusCode: StatusCodes.Status401Unauthorized);
    }

    /// <summary>Returns the signed-in user as currently stored, with their current role.</summary>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The signed-in user's ID, email, display name and roles.</response>
    /// <response code="401">The request has no valid access token, or the account no longer exists.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken cancellationToken)
    {
        var user = await accountService.GetCurrentAsync(cancellationToken);
        return user is null ? Unauthorized() : user;
    }
}
