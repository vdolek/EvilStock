namespace EvilBrains.EvilStock.Domain.Users;

public static class UserPassword
{
    public const int MinLength = 12;

    public const int MaxLength = 128;

    public static bool IsValid(string password)
    {
        return password.Length is >= MinLength and <= MaxLength;
    }
}
