namespace Cinema.Identity;

public static class UserConstraints
{
    public const int EmailMaxLength = 256;

    public const int PasswordMinLength = 6;

    public const int PasswordMaxLength = 100;
}

public static class UserProfileConstraints
{
    public const int DisplayNameMinLength = 2;

    public const int DisplayNameMaxLength = 50;

    public const int FirstNameMaxLength = 100;

    public const int LastNameMaxLength = 100;
}
