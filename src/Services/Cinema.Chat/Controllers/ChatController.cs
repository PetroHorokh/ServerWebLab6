using System.Net.Mime;
using Cinema.Chat.Models;
using Cinema.Chat.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Cinema.Chat.Controllers;

/// <summary>
/// Movie chats. Guests can read public messages; admins and members can also post messages with up to
/// 5 attached files and send private messages that only the sender and admins can see. Admins can delete
/// messages and read every private message.
/// </summary>
/// <remarks>Every post and deletion is also broadcast live through the SignalR hub at <c>/hubs/chat</c>.</remarks>
[Route("api/chat")]
[Authorize(Roles = AppRoles.AdminOrMember)]
public class ChatController(IChatService chatService) : ApiControllerBase
{
    private const long MaxSendRequestBytes =
        (long)ChatAttachmentConstraints.MaxFileSizeBytes * ChatAttachmentConstraints.MaxFilesPerMessage + 1024 * 1024;

    /// <summary>Returns a movie's chat messages that the caller is allowed to see.</summary>
    /// <remarks>
    /// Without <c>afterId</c> the latest 50 messages are returned. To catch up later, pass the last message ID
    /// you have as <c>afterId</c> and the previous response's <c>syncedAt</c> as <c>since</c>: the response then
    /// holds the newer messages and the IDs of messages deleted since then.
    /// </remarks>
    /// <param name="movieId">The movie's ID.</param>
    /// <param name="afterId">The last message the caller already has.</param>
    /// <param name="since">The <c>syncedAt</c> value of the caller's previous request.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The messages, the deleted message IDs and the new <c>syncedAt</c>.</response>
    /// <response code="404">No movie has this ID.</response>
    [HttpGet("movies/{movieId:guid}/messages")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChatUpdatesViewModel>> GetMessages(
        Guid movieId,
        Guid? afterId,
        DateTimeOffset? since,
        CancellationToken cancellationToken)
    {
        if (!await chatService.MovieExistsAsync(movieId, cancellationToken))
        {
            return NotFound();
        }

        return await chatService.GetUpdatesAsync(movieId, afterId, since?.UtcDateTime, cancellationToken);
    }

    /// <summary>Posts a message to a movie's chat. Requires the Admin or Member role.</summary>
    /// <remarks>
    /// The text may be empty when files are attached. Up to 5 files of at most 5 MB each are accepted:
    /// JPG, PNG, GIF, WebP, PDF, TXT, CSV, DOCX, XLSX, PPTX and ZIP. A file's content must match its extension.
    /// </remarks>
    /// <param name="movieId">The movie's ID.</param>
    /// <param name="input">The message text and whether it is private.</param>
    /// <param name="files">The attached files.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="201">The message was posted; the body is the new message and <c>Location</c> points to it.</response>
    /// <response code="400">The message is empty or too long, or a file was rejected.</response>
    /// <response code="401">The request has no valid access token.</response>
    /// <response code="403">The user may no longer post, for example because an admin locked the account.</response>
    /// <response code="404">No movie has this ID.</response>
    [HttpPost("movies/{movieId:guid}/messages")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxSendRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxSendRequestBytes)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChatMessageViewModel>> Send(
        Guid movieId,
        [FromForm] ChatMessageCreateModel input,
        [FromForm] List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var result = await chatService.SendAsync(movieId, input, files.Select(ToUpload).ToList(), cancellationToken);
        if (!result.Succeeded)
        {
            return ServiceError(result.Status, result.Error);
        }

        return CreatedAtAction(nameof(GetMessage), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Returns one chat message, if the caller is allowed to see it.</summary>
    /// <param name="id">The message's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The message.</response>
    /// <response code="404">The message doesn't exist, was deleted, or is private and the caller isn't its sender or an admin.</response>
    [HttpGet("messages/{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChatMessageViewModel>> GetMessage(Guid id, CancellationToken cancellationToken)
    {
        var message = await chatService.GetAsync(id, cancellationToken);
        return message is null ? NotFound() : message;
    }

    /// <summary>Deletes a chat message and its attached files. Requires the Admin role.</summary>
    /// <param name="id">The message's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="204">The message was deleted.</response>
    /// <response code="401">The request has no valid access token.</response>
    /// <response code="403">The signed-in user isn't an admin.</response>
    /// <response code="404">The message doesn't exist or was already deleted.</response>
    [HttpDelete("messages/{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteMessage(Guid id, CancellationToken cancellationToken) =>
        NoContentOrError(await chatService.DeleteAsync(id, cancellationToken));

    /// <summary>Downloads a file attached to a chat message.</summary>
    /// <remarks>Images are served inline, every other type as a download.</remarks>
    /// <param name="id">The attachment's ID.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The file.</response>
    /// <response code="404">The file doesn't exist, its message was deleted, or the message is private and the caller isn't its sender or an admin.</response>
    [HttpGet("attachments/{id:guid}")]
    [AllowAnonymous]
    [Produces(MediaTypeNames.Application.Octet)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetAttachment(Guid id, CancellationToken cancellationToken)
    {
        var file = await chatService.GetAttachmentAsync(id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
        Response.Headers.CacheControl = "private, max-age=3600";

        if (!file.IsImage)
        {
            return File(file.Content, file.ContentType, file.FileName);
        }

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(file.FileName);
        Response.Headers.ContentDisposition = disposition.ToString();
        return File(file.Content, file.ContentType);
    }

    /// <summary>Lists the latest 200 private messages from all movies, newest first. Requires the Admin role.</summary>
    /// <param name="movieId">Only return the private messages of this movie.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The messages, the number of private messages per movie and the total count.</response>
    /// <response code="401">The request has no valid access token.</response>
    /// <response code="403">The signed-in user isn't an admin.</response>
    [HttpGet("private")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PrivateMessagesViewModel>> GetPrivateMessages(Guid? movieId, CancellationToken cancellationToken)
    {
        var model = await chatService.GetPrivateMessagesAsync(movieId, cancellationToken);
        return model is null ? Forbid() : model;
    }

    private static ChatAttachmentUploadModel ToUpload(IFormFile file) => new()
    {
        FileName = file.FileName,
        Length = file.Length,
        OpenReadStream = file.OpenReadStream,
    };
}
