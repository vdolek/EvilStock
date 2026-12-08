namespace EvilBrains.EvilStock.Business.Auth;

public enum RefreshFailure
{
    Rejected = 0,

    /// <summary>
    /// Another tab rotated the token a moment ago; the cookie holds its replacement and the caller retries.
    /// </summary>
    Raced = 1,
}
