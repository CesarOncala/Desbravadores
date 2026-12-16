using System.ComponentModel.DataAnnotations;
using Desbravadores.models;

namespace Desbravadores.Contracts;

/// <summary>Public view of a user. Never contains the password hash.</summary>
public sealed record UsuarioResponse(
    int Id,
    string? Name,
    string? Email,
    Usuario.Roles Role,
    int YearOfBirth,
    int Score,
    int Nivel,
    int? UnidadeId,
    UnidadeResumo? Unidade);

public sealed record LoginResponse(UsuarioResponse User, string Jwt);

/// <summary>Shape used by the app's select boxes: <c>{ item, id, obj }</c>.</summary>
public sealed record SelectItem<T>(string? Item, int Id, T Obj);

public sealed class UpdateUsuarioRequest
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [StringLength(100, MinimumLength = 1)]
    public string? Name { get; set; }

    [Range(1900, 2100, ErrorMessage = "Ano de nascimento inválido.")]
    public int? YearOfBirth { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "A pontuação não pode ser negativa.")]
    public int? Score { get; set; }

    /// <summary>Number of completed classes (the app shows six: Amigo ... Guia).</summary>
    [Range(0, 6, ErrorMessage = "O nível deve estar entre 0 e 6.")]
    public int? Nivel { get; set; }
}

public sealed class ChangeRoleRequest
{
    [Required]
    [EnumDataType(typeof(Usuario.Roles))]
    public Usuario.Roles? Role { get; set; }
}
