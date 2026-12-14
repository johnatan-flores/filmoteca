namespace Filmoteca.Api.Tmdb;

// Configurações do TMDB. O Token vem da variável de ambiente TMDB__TOKEN (segredo do Codespace)
public class TmdbOptions
{
    public const string Secao = "Tmdb";

    public string BaseUrl { get; set; } = "https://api.themoviedb.org/3/";
    public string ImagemBaseUrl { get; set; } = "https://image.tmdb.org/t/p/w342";
    public string Idioma { get; set; } = "pt-BR";
    public string Token { get; set; } = string.Empty;
}
