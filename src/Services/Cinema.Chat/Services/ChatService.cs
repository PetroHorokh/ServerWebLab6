using System.ComponentModel.DataAnnotations;
using Cinema.Chat.Data;
using Cinema.Chat.Models;
using Cinema.Contracts;
using Cinema.ServiceDefaults;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace Cinema.Chat.Services;

public interface IChatService
{
    Task<bool> MovieExistsAsync(Guid movieId, CancellationToken cancellationToken = default);

    Task<ChatUpdatesViewModel> GetUpdatesAsync(Guid movieId, Guid? afterMessageId, DateTime? sinceUtc, CancellationToken cancellationToken = default);

    Task<ChatMessageViewModel?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<ChatMessageViewModel>> SendAsync(
        Guid movieId,
        ChatMessageCreateModel model,
        IReadOnlyList<ChatAttachmentUploadModel> attachments,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PrivateMessagesViewModel?> GetPrivateMessagesAsync(Guid? movieId, CancellationToken cancellationToken = default);

    Task<ChatAttachmentFileViewModel?> GetAttachmentAsync(Guid id, CancellationToken cancellationToken = default);
}

internal interface IChatNotifier
{
    Task MessagePostedAsync(ChatMessageViewModel message, IReadOnlyCollection<Guid> privateAudience);

    Task MessageDeletedAsync(Guid movieId, Guid messageId, IReadOnlyCollection<Guid> privateAudience);
}

internal sealed class ChatService(
    ChatDbContext db,
    ICurrentUserService currentUser,
    IChatNotifier chatNotifier,
    AuditStamper auditStamper,
    IPublishEndpoint publishEndpoint) : IChatService
{
    public const int HistorySize = 50;

    public const int PrivateInboxSize = 200;

    private const int MaxNewMessages = 200;

    private const string NoLongerAllowedMessage = "You can't write in this chat any more. Reload the page to see your current access.";

    private static readonly TimeSpan SyncOverlap = TimeSpan.FromSeconds(5);

    public Task<bool> MovieExistsAsync(Guid movieId, CancellationToken cancellationToken = default) =>
        db.Movies.AnyAsync(m => m.Id == movieId, cancellationToken);

    public async Task<ChatUpdatesViewModel> GetUpdatesAsync(
        Guid movieId,
        Guid? afterMessageId,
        DateTime? sinceUtc,
        CancellationToken cancellationToken = default)
    {
        var syncedAt = auditStamper.UtcNow;
        var viewer = await GetViewerAsync(cancellationToken);
        var visible = VisibleTo(WithDetails(db.Messages.AsNoTracking()), viewer).Where(m => m.MovieId == movieId);

        List<ChatMessage> messages;
        if (afterMessageId is { } lastSeenId)
        {
            var after = await db.Messages
                .Where(m => m.Id == lastSeenId && m.MovieId == movieId)
                .Select(m => (DateTime?)m.PostedDateTime)
                .FirstOrDefaultAsync(cancellationToken);

            messages = after is null
                ? []
                : await visible
                    .Where(m => m.PostedDateTime > after.Value)
                    .OrderBy(m => m.PostedDateTime)
                    .ThenBy(m => m.Id)
                    .Take(MaxNewMessages)
                    .ToListAsync(cancellationToken);
        }
        else
        {
            messages = await visible
                .OrderByDescending(m => m.PostedDateTime)
                .ThenByDescending(m => m.Id)
                .Take(HistorySize)
                .ToListAsync(cancellationToken);
            messages.Reverse();
        }

        var removedIds = sinceUtc is { } since && since > DateTime.MinValue + SyncOverlap
            ? await db.Messages
                .Where(m => m.MovieId == movieId && m.IsDeleted && m.ModifiedDateTime > since - SyncOverlap)
                .Select(m => m.Id)
                .ToListAsync(cancellationToken)
            : [];

        return new ChatUpdatesViewModel
        {
            Messages = messages.Select(ToViewModel).ToList(),
            RemovedMessageIds = removedIds,
            SyncedAt = syncedAt,
        };
    }

    public async Task<ChatMessageViewModel?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var message = await WithDetails(db.Messages.AsNoTracking()).FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (message is null || message.IsDeleted)
        {
            return null;
        }

        var viewer = await GetViewerAsync(cancellationToken);
        return viewer.CanSee(message) ? ToViewModel(message) : null;
    }

    public async Task<ServiceResult<ChatMessageViewModel>> SendAsync(
        Guid movieId,
        ChatMessageCreateModel model,
        IReadOnlyList<ChatAttachmentUploadModel> attachments,
        CancellationToken cancellationToken = default)
    {
        var viewer = await GetViewerAsync(cancellationToken);
        if (viewer is not { UserId: { } authorId, RoleTag: { } roleTag })
        {
            return ServiceResult<ChatMessageViewModel>.Forbidden(NoLongerAllowedMessage);
        }

        if (!await MovieExistsAsync(movieId, cancellationToken))
        {
            return ServiceResult<ChatMessageViewModel>.NotFound();
        }

        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(model, new ValidationContext(model), validationResults, validateAllProperties: true))
        {
            return ServiceResult<ChatMessageViewModel>.Invalid(validationResults[0].ErrorMessage ?? "The message is not valid.");
        }

        if (string.IsNullOrWhiteSpace(model.Message) && attachments.Count == 0)
        {
            return ServiceResult<ChatMessageViewModel>.Invalid("Write a message or attach a file.");
        }

        var (fileError, files) = await ChatAttachmentRules.ReadAsync(attachments, cancellationToken);
        if (fileError is not null)
        {
            return ServiceResult<ChatMessageViewModel>.Invalid(fileError);
        }

        var message = auditStamper.StampCreated(
            new ChatMessage
            {
                MovieId = movieId,
                UserId = authorId,
                RoleTag = roleTag,
                Message = (model.Message ?? string.Empty).Trim(),
                IsPrivate = model.IsPrivate,
            },
            authorId);
        message.PostedDateTime = message.CreatedDateTime;

        foreach (var file in files)
        {
            message.Attachments.Add(auditStamper.StampCreated(
                new ChatAttachment
                {
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    SizeBytes = file.Content.Length,
                    Data = new ChatAttachmentData { Content = file.Content },
                },
                authorId));
        }

        db.Messages.Add(message);
        await db.SaveChangesAsync(cancellationToken);

        var saved = ToViewModel(await WithDetails(db.Messages.AsNoTracking()).FirstAsync(m => m.Id == message.Id, CancellationToken.None));
        var audience = saved.IsPrivate ? await GetPrivateAudienceAsync(authorId) : [];
        await chatNotifier.MessagePostedAsync(saved, audience);
        await PublishMessageCountAsync(authorId);

        return ServiceResult<ChatMessageViewModel>.Success(saved);
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var viewer = await GetViewerAsync(cancellationToken);
        if (!viewer.IsAdmin)
        {
            return ServiceResult.Forbidden("Only admins can delete messages.");
        }

        var message = await db.Messages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (message is null || message.IsDeleted)
        {
            return ServiceResult.NotFound();
        }

        message.IsDeleted = true;
        auditStamper.StampModified(message);
        await db.SaveChangesAsync(cancellationToken);

        var audience = message.IsPrivate ? await GetPrivateAudienceAsync(message.UserId) : [];
        await chatNotifier.MessageDeletedAsync(message.MovieId, message.Id, audience);
        await PublishMessageCountAsync(message.UserId);

        return ServiceResult.Success();
    }

    public async Task<PrivateMessagesViewModel?> GetPrivateMessagesAsync(Guid? movieId, CancellationToken cancellationToken = default)
    {
        var viewer = await GetViewerAsync(cancellationToken);
        if (!viewer.IsAdmin)
        {
            return null;
        }

        var movies = await db.Messages
            .Where(m => m.IsPrivate && !m.IsDeleted)
            .GroupBy(m => new { m.MovieId, m.Movie.Title })
            .Select(g => new PrivateMessageMovieViewModel { MovieId = g.Key.MovieId, Title = g.Key.Title, Count = g.Count() })
            .OrderBy(m => m.Title)
            .ToListAsync(cancellationToken);

        var messages = await WithDetails(db.Messages.AsNoTracking())
            .Where(m => m.IsPrivate && !m.IsDeleted && (movieId == null || m.MovieId == movieId))
            .OrderByDescending(m => m.PostedDateTime)
            .ThenByDescending(m => m.Id)
            .Take(PrivateInboxSize)
            .ToListAsync(cancellationToken);

        return new PrivateMessagesViewModel
        {
            Messages = messages.Select(ToViewModel).ToList(),
            Movies = movies,
            SelectedMovieId = movieId,
            TotalCount = movies.Where(m => movieId is null || m.MovieId == movieId).Sum(m => m.Count),
            Limit = PrivateInboxSize,
        };
    }

    public async Task<ChatAttachmentFileViewModel?> GetAttachmentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var attachment = await db.Attachments.AsNoTracking()
            .Include(a => a.ChatMessage)
            .Include(a => a.Data)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (attachment is null || attachment.ChatMessage.IsDeleted)
        {
            return null;
        }

        if (attachment.ChatMessage.IsPrivate && !(await GetViewerAsync(cancellationToken)).CanSee(attachment.ChatMessage))
        {
            return null;
        }

        return new ChatAttachmentFileViewModel
        {
            FileName = attachment.FileName,
            ContentType = attachment.ContentType,
            Content = attachment.Data.Content,
        };
    }

    public static async Task PublishMessageCountsAsync(ChatDbContext db, IPublishEndpoint publishEndpoint, IReadOnlyCollection<Guid> userIds)
    {
        var counts = await db.Messages
            .Where(m => userIds.Contains(m.UserId) && !m.IsDeleted)
            .GroupBy(m => m.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);

        await publishEndpoint.PublishBatch(userIds.Select(id => new UserMessageCountChanged(id, counts.GetValueOrDefault(id))));
    }

    private Task PublishMessageCountAsync(Guid userId) => PublishMessageCountsAsync(db, publishEndpoint, [userId]);

    private async Task<ChatViewer> GetViewerAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated)
        {
            return ChatViewer.Guest;
        }

        var user = await db.Users.FindAsync([currentUser.UserId], cancellationToken) ?? await AddUserFromTokenAsync(cancellationToken);
        if (user.IsDeleted || user.IsLockedByAdmin)
        {
            return ChatViewer.Guest;
        }

        var roleTag = user.Role is AppRoles.Admin or AppRoles.Member ? user.Role : null;
        return new ChatViewer(user.Id, roleTag);
    }

    private async Task<UserReplica> AddUserFromTokenAsync(CancellationToken cancellationToken)
    {
        var user = new UserReplica
        {
            Id = currentUser.UserId,
            DisplayName = string.IsNullOrWhiteSpace(currentUser.DisplayName) ? "User" : currentUser.DisplayName,
            Role = currentUser.IsInRole(AppRoles.Admin) ? AppRoles.Admin
                : currentUser.IsInRole(AppRoles.Member) ? AppRoles.Member
                : string.Empty,
        };

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return user;
        }
        catch (DbUpdateException)
        {
            db.Entry(user).State = EntityState.Detached;
            return await db.Users.FirstAsync(u => u.Id == user.Id, cancellationToken);
        }
    }

    private async Task<IReadOnlyCollection<Guid>> GetPrivateAudienceAsync(Guid authorId)
    {
        var admins = await db.Users
            .Where(u => u.Role == AppRoles.Admin && !u.IsLockedByAdmin && !u.IsDeleted)
            .Select(u => u.Id)
            .ToListAsync();

        return admins.Append(authorId).Distinct().ToList();
    }

    private static IQueryable<ChatMessage> WithDetails(IQueryable<ChatMessage> query) =>
        query
            .Include(m => m.Author)
            .Include(m => m.Movie)
            .Include(m => m.Attachments.OrderBy(a => a.Id));

    private static IQueryable<ChatMessage> VisibleTo(IQueryable<ChatMessage> query, ChatViewer viewer)
    {
        var isAdmin = viewer.IsAdmin;
        var viewerId = viewer.UserId;
        return query.Where(m => !m.IsDeleted && (!m.IsPrivate || isAdmin || m.UserId == viewerId));
    }

    private static ChatMessageViewModel ToViewModel(ChatMessage message) => new()
    {
        Id = message.Id,
        MovieId = message.MovieId,
        MovieTitle = message.Movie.Title,
        AuthorId = message.UserId,
        AuthorName = message.Author.DisplayName,
        RoleTag = message.RoleTag,
        Message = message.Message,
        PostedDateTime = DateTime.SpecifyKind(message.PostedDateTime, DateTimeKind.Utc),
        IsPrivate = message.IsPrivate,
        Attachments = message.Attachments
            .Select(a => new ChatAttachmentViewModel { Id = a.Id, FileName = a.FileName, ContentType = a.ContentType, SizeBytes = a.SizeBytes })
            .ToList(),
    };

    private sealed record ChatViewer(Guid? UserId, string? RoleTag)
    {
        public static ChatViewer Guest { get; } = new(null, null);

        public bool IsAdmin => RoleTag == AppRoles.Admin;

        public bool CanSee(ChatMessage message) => !message.IsPrivate || IsAdmin || message.UserId == UserId;
    }
}
