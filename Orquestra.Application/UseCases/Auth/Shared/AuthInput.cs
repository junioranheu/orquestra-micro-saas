using System.ComponentModel.DataAnnotations;

namespace Orquestra.Application.UseCases.Auth.Shared;

public sealed class AuthInput
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}