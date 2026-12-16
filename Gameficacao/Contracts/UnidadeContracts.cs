using System.ComponentModel.DataAnnotations;

namespace Desbravadores.Contracts;

/// <summary>Reference to an existing entity by id; other properties sent by the client are ignored.</summary>
public sealed class IdRef
{
    public int Id { get; set; }
}

public sealed record UnidadeResumo(int Id, string? Name, int AgeTrack, char Sex, int LiderId);

public sealed record UnidadeResponse(
    int Id,
    string? Name,
    int AgeTrack,
    char Sex,
    int LiderId,
    IReadOnlyList<UsuarioResponse> Membros);

public sealed class UnidadeRequest
{
    public int Id { get; set; }

    [Required(ErrorMessage = "O nome da unidade é obrigatório.")]
    [StringLength(100)]
    public string? Name { get; set; }

    [Range(0, 120)]
    public int AgeTrack { get; set; }

    public char Sex { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione o líder da unidade.")]
    public int LiderId { get; set; }

    public List<IdRef>? Membros { get; set; }
}
