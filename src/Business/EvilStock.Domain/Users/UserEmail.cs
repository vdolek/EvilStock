namespace EvilBrains.EvilStock.Domain.Users;

public static class UserEmail
{
    public const int MaxLength = 256;

    /// <summary>
    /// Trimmed and lower case, so sign-in ignores the case the address is typed in.
    /// </summary>
    public static string Normalize(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
