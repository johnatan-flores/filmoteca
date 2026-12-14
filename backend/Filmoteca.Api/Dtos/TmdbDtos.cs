namespace Filmoteca.Api.Dtos;

public record TmdbResultadoDto(
    int TmdbId,
    string Titulo,
    string? TituloOriginal,
    int? Ano,
    string? Sinopse,
    string? PosterUrl,
    bool JaCadastrado);

public record TmdbBuscaRespostaDto(
    int Pagina,
    int TotalPaginas,
    int TotalResultados,
    List<TmdbResultadoDto> Resultados);
