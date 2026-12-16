using System.ComponentModel.DataAnnotations;
using Desbravadores.models;

namespace Desbravadores.Contracts;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(100)]
    public string? Name { get; set; }

    [Required(ErrorMessage = "O email é obrigatório.")]
    [EmailAddress(ErrorMessage = "Email inválido.")]
    [StringLength(256)]
    public string? Email { get; set; }

    [Required(ErrorMessage = "A senha é obrigatória.")]
    [StringLength(128, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 128 caracteres.")]
    public string? Password { get; set; }

    [Range(1900, 2100, ErrorMessage = "Ano de nascimento inválido.")]
    public int YearOfBirth { get; set; }

    /// <summary>
    /// Requested role. Ignored (always <see cref="Usuario.Roles.Desbravador"/>) unless the
    /// request is made by an authenticated Lider.
    /// </summary>
    public Usuario.Roles? Role { get; set; }
}

public sealed class LoginRequest
{
    [Required]
    public string? Email { get; set; }

    [Required]
    public string? Password { get; set; }
}
