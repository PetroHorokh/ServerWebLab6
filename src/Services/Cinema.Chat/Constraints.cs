namespace Cinema.Chat;

public static class ChatMessageConstraints
{
    public const int MessageMaxLength = 1000;

    public const int RoleTagMaxLength = 20;
}

public static class ChatAttachmentConstraints
{
    public const int FileNameMaxLength = 255;

    public const int ContentTypeMaxLength = 100;

    public const int MaxFileSizeBytes = 5 * 1024 * 1024;

    public const int MaxFilesPerMessage = 5;
}

public static class ReplicaConstraints
{
    public const int MovieTitleMaxLength = 200;

    public const int DisplayNameMaxLength = 50;

    public const int RoleMaxLength = 20;
}
