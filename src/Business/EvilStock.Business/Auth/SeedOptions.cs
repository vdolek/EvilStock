using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Users;

namespace EvilBrains.EvilStock.Business.Auth;

/// <summary>
/// The user created when none exists. Blank counts as unset: compose's <c>${VAR:-}</c> hands over an empty string.
/// </summary>
public sealed record SeedOptions
{
    [EmailAddress]
    [StringLength(UserEmail.MaxLength)]
    public string? Email
    {
        get;
        init => field = Unset(value);
    }

    [StringLength(UserPassword.MaxLength, MinimumLength = UserPassword.MinLength)]
    public string? Password
    {
        get;
        init => field = Unset(value);
    }

    private static string? Unset(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
