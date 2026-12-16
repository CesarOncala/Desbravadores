using System.ComponentModel.DataAnnotations;

namespace Desbravadores.Contracts;

public sealed record AtividadeResponse(
    int Id,
    string? Titulo,
    string? Descricao,
    string? Relatorio,
    bool Finalizada,
    int? UnidadeId,
    UnidadeResumo? Unidade,
    IReadOnlyList<UsuarioResponse> Desbravadores);

public sealed class AtividadeCreateRequest
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(200)]
    public string? Titulo { get; set; }

    [Required(ErrorMessage = "A descrição é obrigatória.")]
    public string? Descricao { get; set; }

    public int? UnidadeId { get; set; }

    /// <summary>The app sends the whole unit object; only its id is used.</summary>
    public IdRef? Unidade { get; set; }

    public List<IdRef>? Desbravadores { get; set; }
}

public sealed class AtividadeUpdateRequest
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    public string? Relatorio { get; set; }

    /// <summary>Only applied when the caller is a Lider.</summary>
    [StringLength(200)]
    public string? Titulo { get; set; }

    /// <summary>Only applied when the caller is a Lider.</summary>
    public string? Descricao { get; set; }
}
