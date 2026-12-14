using Filmoteca.Api.Models;

namespace Filmoteca.Api.Dtos;

// Converte entre entidade e DTOs num lugar só (sem espalhar pelo controller)
public static class FilmeMapeamento
{
    public static FilmeRespostaDto ParaResposta(this Filme f) => new(
        f.Id, f.TmdbId, f.Titulo, f.TituloOriginal, f.Ano, f.Sinopse, f.PosterPath,
        f.Generos, f.Status, f.Nota, f.Review, f.DataAssistido, f.CriadoEm, f.AtualizadoEm);

    public static Filme ParaEntidade(this FilmeEntradaDto dto)
    {
        var filme = new Filme();
        dto.AplicarEm(filme);
        return filme;
    }

    public static void AplicarEm(this FilmeEntradaDto dto, Filme filme)
    {
        filme.Titulo = dto.Titulo.Trim();
        filme.TituloOriginal = dto.TituloOriginal?.Trim();
        filme.Ano = dto.Ano;
        filme.Sinopse = dto.Sinopse;
        filme.PosterPath = dto.PosterPath;
        filme.TmdbId = dto.TmdbId;
        filme.Status = dto.Status;
        filme.Nota = dto.Nota;
        filme.Review = dto.Review?.Trim();
        filme.DataAssistido = dto.DataAssistido;
        filme.AtualizadoEm = DateTime.UtcNow;

        // Remove gêneros vazios e repetidos ("Drama" e "drama" contam como um)
        filme.Generos = dto.Generos
            .Where(g => !string.IsNullOrWhiteSpace(g))
            .Select(g => g.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
