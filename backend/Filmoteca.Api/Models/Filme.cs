namespace Filmoteca.Api.Models;

public class Filme
{
    public int Id { get; set; }

    // Dados vindos do TMDB (opcionais: dá pra cadastrar manualmente)
    public int? TmdbId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? TituloOriginal { get; set; }
    public int? Ano { get; set; }
    public string? Sinopse { get; set; }
    public string? PosterPath { get; set; }
    public List<string> Generos { get; set; } = [];

    // Dados do usuário
    public StatusFilme Status { get; set; } = StatusFilme.QueroAssistir;
    public int? Nota { get; set; }          // 1 a 5
    public string? Review { get; set; }
    public DateOnly? DataAssistido { get; set; }

    // Auditoria
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public DateTime AtualizadoEm { get; set; } = DateTime.UtcNow;
}
