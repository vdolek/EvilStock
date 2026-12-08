using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Users;

namespace EvilBrains.EvilStock.Api.Contract.Auth;

public sealed record PasswordChange
{
    [Required]
    [StringLength(UserPassword.MaxLength)]
    public required string CurrentPassword { get; init; }

    [Required]
    [StringLength(UserPassword.MaxLength, MinimumLength = UserPassword.MinLength)]
    public required string NewPassword { get; init; }
}
