using System.Security.Claims;
using Cinema.Chat.Models;
using Cinema.Chat.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Cinema.Chat.Hubs;

/// <summary>
/// Live movie chat at <see cref="Path"/>. Every movie is a SignalR group; guests can join and read,
/// admins and members can also send. Pass the access token as the <c>access_token</c> query parameter.
/// </summary>
public sealed class ChatHub(IChatService chatService) : Hub<IChatClient>
{
    /// <summary>The URL path the hub is mapped to.</summary>
    public const string Path = ServiceDefaultsExtensions.HubPathPrefix + "/chat";

    private const string ChatClosedMessage = "This movie no longer exists, so its chat is closed.";

    /// <summary>Returns the SignalR group name of a movie's chat.</summary>
    /// <param name="movieId">The movie's ID.</param>
    public static string MovieGroup(Guid movieId) => $"movie:{movieId}";

    /// <summary>
    /// Joins the movie's chat and returns the messages after <paramref name="afterId"/> and the IDs deleted
    /// since <paramref name="since"/>, or null when the movie doesn't exist.
    /// </summary>
    /// <param name="movieId">The movie's ID.</param>
    /// <param name="afterId">The last message the caller already has; null returns the latest messages.</param>
    /// <param name="since">The <c>SyncedAt</c> value of the caller's previous sync, in UTC.</param>
    public async Task<ChatUpdatesViewModel?> JoinMovie(Guid movieId, Guid? afterId, DateTime? since)
    {
        if (!await chatService.MovieExistsAsync(movieId, Context.ConnectionAborted))
        {
            return null;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, MovieGroup(movieId), Context.ConnectionAborted);
        return await chatService.GetUpdatesAsync(movieId, afterId, since, Context.ConnectionAborted);
    }

    /// <summary>Stops receiving the movie's chat messages.</summary>
    /// <param name="movieId">The movie's ID.</param>
    public Task LeaveMovie(Guid movieId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, MovieGroup(movieId), Context.ConnectionAborted);

    /// <summary>Posts a text message to the movie's chat.</summary>
    /// <param name="movieId">The movie's ID.</param>
    /// <param name="message">The message text.</param>
    /// <param name="isPrivate">True to make the message visible only to its sender and admins.</param>
    [Authorize(Roles = AppRoles.AdminOrMember)]
    public async Task<ChatSendResponse> SendMessage(Guid movieId, string? message, bool isPrivate)
    {
        var input = new ChatMessageCreateModel { Message = message, IsPrivate = isPrivate };
        var result = await chatService.SendAsync(movieId, input, [], Context.ConnectionAborted);

        return result.Status switch
        {
            ServiceResultStatus.Success => new ChatSendResponse(result.Value, null, false),
            ServiceResultStatus.NotFound => new ChatSendResponse(null, ChatClosedMessage, true),
            ServiceResultStatus.Forbidden => new ChatSendResponse(null, result.Error, true),
            _ => new ChatSendResponse(null, result.Error, false),
        };
    }
}

/// <summary>The events <see cref="ChatHub"/> sends to connected clients.</summary>
public interface IChatClient
{
    /// <summary>A message was posted to a chat the client sees.</summary>
    /// <param name="message">The new message.</param>
    Task MessagePosted(ChatMessageViewModel message);

    /// <summary>A message was deleted.</summary>
    /// <param name="movieId">The movie the message belonged to.</param>
    /// <param name="messageId">The deleted message's ID.</param>
    Task MessageDeleted(Guid movieId, Guid messageId);
}

/// <summary>The result of <see cref="ChatHub.SendMessage"/>.</summary>
/// <param name="Message">The posted message, or null when it was rejected.</param>
/// <param name="Error">Why the message was rejected.</param>
/// <param name="ChatClosed">True when the caller can't post to this chat any more.</param>
public sealed record ChatSendResponse(ChatMessageViewModel? Message, string? Error, bool ChatClosed);

internal sealed class HubCallerUser
{
    public ClaimsPrincipal? Principal { get; set; }
}

internal sealed class CurrentUserHubFilter : IHubFilter
{
    public ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        invocationContext.ServiceProvider.GetRequiredService<HubCallerUser>().Principal = invocationContext.Context.User;
        return next(invocationContext);
    }
}

internal sealed class HubAwareCurrentUserService(IHttpContextAccessor httpContextAccessor, HubCallerUser hubCallerUser)
    : HttpContextCurrentUserService(httpContextAccessor)
{
    protected override ClaimsPrincipal? Principal => hubCallerUser.Principal ?? base.Principal;
}

internal sealed class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst(CinemaClaimTypes.UserId)?.Value;
}

internal sealed class SignalRChatNotifier(IHubContext<ChatHub, IChatClient> hubContext) : IChatNotifier
{
    public Task MessagePostedAsync(ChatMessageViewModel message, IReadOnlyCollection<Guid> privateAudience) =>
        message.IsPrivate
            ? hubContext.Clients.Users(ToUserIds(privateAudience)).MessagePosted(message)
            : hubContext.Clients.Group(ChatHub.MovieGroup(message.MovieId)).MessagePosted(message);

    public async Task MessageDeletedAsync(Guid movieId, Guid messageId, IReadOnlyCollection<Guid> privateAudience)
    {
        await hubContext.Clients.Group(ChatHub.MovieGroup(movieId)).MessageDeleted(movieId, messageId);

        if (privateAudience.Count > 0)
        {
            await hubContext.Clients.Users(ToUserIds(privateAudience)).MessageDeleted(movieId, messageId);
        }
    }

    private static List<string> ToUserIds(IEnumerable<Guid> userIds) => userIds.Select(id => id.ToString()).ToList();
}
