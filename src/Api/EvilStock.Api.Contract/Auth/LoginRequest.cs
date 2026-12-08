using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Users;

namespace EvilBrains.EvilStock.Api.Contract.Auth;

public sealed record LoginRequest
{
    [Required]
    [StringLength(UserEmail.MaxLength)]
    public required string Email { get; init; }

    [Required]
    [StringLength(UserPassword.MaxLength)]
    public required string Password { get; init; }
}
