using System.ComponentModel.DataAnnotations;
using Cinema.Chat.Services;
using Cinema.ServiceDefaults;

namespace Cinema.Chat.Models;

/// <summary>The text of a new chat message.</summary>
public class ChatMessageCreateModel
{
    /// <summary>The message text; it may be empty when files are attached.</summary>
    [StringLength(ChatMessageConstraints.MessageMaxLength, ErrorMessage = "A message can be at most {1} characters long.")]
    public string? Message { get; set; }

    /// <summary>True to make the message visible only to its sender and admins.</summary>
    public bool IsPrivate { get; set; }
}

/// <summary>A file attached to a chat message.</summary>
public class ChatAttachmentViewModel
{
    /// <summary>The attachment's ID, used by <c>GET /api/chat/attachments/{id}</c>.</summary>
    public Guid Id { get; set; }

    /// <summary>The file name without any path.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>The content type, derived from the extension.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>The size in bytes.</summary>
    public int SizeBytes { get; set; }

    /// <summary>True for images, which are served inline.</summary>
    public bool IsImage => ChatAttachmentRules.IsImageContentType(ContentType);

    /// <summary>The size in B, KB or MB.</summary>
    public string SizeText => FileSizeFormatter.Format(SizeBytes);
}

/// <summary>A chat message.</summary>
public class ChatMessageViewModel
{
    /// <summary>The message's ID.</summary>
    public Guid Id { get; set; }

    /// <summary>The movie whose chat holds the message.</summary>
    public Guid MovieId { get; set; }

    /// <summary>The movie's title.</summary>
    public string MovieTitle { get; set; } = string.Empty;

    /// <summary>The author's user ID.</summary>
    public Guid AuthorId { get; set; }

    /// <summary>The author's current display name.</summary>
    public string AuthorName { get; set; } = string.Empty;

    /// <summary>The author's role when they posted: <c>Admin</c> or <c>Member</c>.</summary>
    public string RoleTag { get; set; } = string.Empty;

    /// <summary>The message text.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>When the message was posted (UTC).</summary>
    public DateTime PostedDateTime { get; set; }

    /// <summary>True when only the sender and admins can see the message.</summary>
    public bool IsPrivate { get; set; }

    /// <summary>The attached files.</summary>
    public List<ChatAttachmentViewModel> Attachments { get; set; } = [];

    /// <summary>True when the author was an admin when they posted.</summary>
    public bool IsAdmin => RoleTag == AppRoles.Admin;
}

/// <summary>What changed in a movie's chat since the caller's last sync.</summary>
public class ChatUpdatesViewModel
{
    /// <summary>The new messages, oldest first.</summary>
    public List<ChatMessageViewModel> Messages { get; set; } = [];

    /// <summary>The IDs of messages deleted since <c>since</c>.</summary>
    public List<Guid> RemovedMessageIds { get; set; } = [];

    /// <summary>Pass this as <c>since</c> on the next sync.</summary>
    public DateTime SyncedAt { get; set; }
}

/// <summary>The number of private messages in one movie's chat.</summary>
public class PrivateMessageMovieViewModel
{
    /// <summary>The movie's ID.</summary>
    public Guid MovieId { get; set; }

    /// <summary>The movie's title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The number of private messages.</summary>
    public int Count { get; set; }
}

/// <summary>The admin inbox of private messages.</summary>
public class PrivateMessagesViewModel
{
    /// <summary>The latest private messages, newest first.</summary>
    public List<ChatMessageViewModel> Messages { get; set; } = [];

    /// <summary>The number of private messages per movie.</summary>
    public List<PrivateMessageMovieViewModel> Movies { get; set; } = [];

    /// <summary>The movie filter, if one was given.</summary>
    public Guid? SelectedMovieId { get; set; }

    /// <summary>The number of private messages matching the filter.</summary>
    public int TotalCount { get; set; }

    /// <summary>The maximum number of messages returned.</summary>
    public int Limit { get; set; }
}

public sealed class ChatAttachmentUploadModel
{
    public required string FileName { get; init; }

    public required long Length { get; init; }

    public required Func<Stream> OpenReadStream { get; init; }
}

public sealed class ChatAttachmentFileViewModel
{
    public required string FileName { get; init; }

    public required string ContentType { get; init; }

    public required byte[] Content { get; init; }

    public bool IsImage => ChatAttachmentRules.IsImageContentType(ContentType);
}
