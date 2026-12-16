using Desbravadores.models;

namespace Desbravadores.Contracts;

public static class Mappings
{
    public static UsuarioResponse ToResponse(this Usuario u, bool includeUnidade = true) => new(
        u.Id, u.Name, u.Email, u.Role, u.YearOfBirth, u.Score, u.Nivel, u.UnidadeId,
        includeUnidade ? u.Unidade?.ToResumo() : null);

    public static UnidadeResumo ToResumo(this Unidade u) => new(u.Id, u.Name, u.AgeTrack, u.Sex, u.LiderId);

    public static UnidadeResponse ToResponse(this Unidade u) => new(
        u.Id, u.Name, u.AgeTrack, u.Sex, u.LiderId,
        u.Membros.Select(m => m.ToResponse(includeUnidade: false)).ToList());

    public static AtividadeResponse ToResponse(this Atividade a) => new(
        a.Id, a.Titulo, a.Descricao, a.Relatorio, a.Finalizada, a.UnidadeId,
        a.Unidade?.ToResumo(),
        a.Desbravadores.Select(d => d.ToResponse(includeUnidade: false)).ToList());

    public static SelectItem<UsuarioResponse> ToSelectItem(this Usuario u) => new(u.Name, u.Id, u.ToResponse());
}
