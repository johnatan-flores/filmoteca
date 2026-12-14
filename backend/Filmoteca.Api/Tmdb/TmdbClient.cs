using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Filmoteca.Api.Tmdb;

// Único ponto da aplicação que conversa com o TMDB
public class TmdbClient(HttpClient http, IOptions<TmdbOptions> options)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower // original_title -> OriginalTitle
    };

    private readonly TmdbOptions _opt = options.Value;

    public async Task<TmdbPaginaBusca> BuscarAsync(string termo, int pagina, CancellationToken ct)
    {
        var url = $"search/movie?query={Uri.EscapeDataString(termo)}&page={pagina}" +
                  $"&language={_opt.Idioma}&include_adult=false";

        return await http.GetFromJsonAsync<TmdbPaginaBusca>(url, Json, ct)
               ?? new TmdbPaginaBusca(pagina, [], 0, 0);
    }

    // Retorna null quando o filme não existe no TMDB
    public async Task<TmdbFilmeDetalhe?> ObterDetalheAsync(int tmdbId, CancellationToken ct)
    {
        using var resposta = await http.GetAsync($"movie/{tmdbId}?language={_opt.Idioma}", ct);

        if (resposta.StatusCode == HttpStatusCode.NotFound)
            return null;

        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadFromJsonAsync<TmdbFilmeDetalhe>(Json, ct);
    }

    public string? MontarPosterUrl(string? posterPath) =>
        string.IsNullOrWhiteSpace(posterPath) ? null : _opt.ImagemBaseUrl + posterPath;

    // "2014-11-05" -> 2014 ; vazio ou inválido -> null
    public static int? ExtrairAno(string? data) =>
        DateOnly.TryParseExact(data, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var d) ? d.Year : null;
}
