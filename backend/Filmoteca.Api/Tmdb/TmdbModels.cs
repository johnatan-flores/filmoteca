namespace Filmoteca.Api.Tmdb;

// Espelham o JSON do TMDB (snake_case convertido automaticamente pelo TmdbClient)
public record TmdbPaginaBusca(int Page, List<TmdbFilmeResumo>? Results, int TotalPages, int TotalResults);

public record TmdbFilmeResumo(
    int Id, string Title, string? OriginalTitle, string? ReleaseDate, string? Overview, string? PosterPath);

public record TmdbFilmeDetalhe(
    int Id, string Title, string? OriginalTitle, string? ReleaseDate, string? Overview,
    string? PosterPath, List<TmdbGenero>? Genres, int? Runtime);

public record TmdbGenero(int Id, string Name);
