using System.ComponentModel.DataAnnotations;
using Cinema.ServiceDefaults;

namespace Cinema.Chat.Data;

internal sealed class ChatMessage : AuditableEntity
{
    public Guid Id { get; set; }

    public Guid MovieId { get; set; }

    public Guid UserId { get; set; }

    [Required(AllowEmptyStrings = true)]
    [StringLength(ChatMessageConstraints.MessageMaxLength)]
    public string Message { get; set; } = string.Empty;

    public DateTime PostedDateTime { get; set; }

    [Required]
    [StringLength(ChatMessageConstraints.RoleTagMaxLength)]
    public string RoleTag { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public bool IsPrivate { get; set; }

    public MovieReplica Movie { get; set; } = null!;

    public UserReplica Author { get; set; } = null!;

    public ICollection<ChatAttachment> Attachments { get; set; } = new List<ChatAttachment>();
}

internal sealed class ChatAttachment : AuditableEntity
{
    public Guid Id { get; set; }

    public Guid ChatMessageId { get; set; }

    [Required]
    [StringLength(ChatAttachmentConstraints.FileNameMaxLength)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [StringLength(ChatAttachmentConstraints.ContentTypeMaxLength)]
    public string ContentType { get; set; } = string.Empty;

    [Range(1, ChatAttachmentConstraints.MaxFileSizeBytes)]
    public int SizeBytes { get; set; }

    public ChatMessage ChatMessage { get; set; } = null!;

    public ChatAttachmentData Data { get; set; } = null!;
}

internal sealed class ChatAttachmentData
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(ChatAttachmentConstraints.MaxFileSizeBytes)]
    public byte[] Content { get; set; } = [];
}

internal sealed class MovieReplica
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(ReplicaConstraints.MovieTitleMaxLength)]
    public string Title { get; set; } = string.Empty;
}

internal sealed class UserReplica
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(ReplicaConstraints.DisplayNameMaxLength)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(ReplicaConstraints.RoleMaxLength)]
    public string Role { get; set; } = string.Empty;

    public bool IsLockedByAdmin { get; set; }

    public bool IsDeleted { get; set; }
}
