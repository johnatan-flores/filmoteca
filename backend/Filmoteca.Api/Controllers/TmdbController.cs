using System.ComponentModel.DataAnnotations;
using Filmoteca.Api.Data;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;
using Filmoteca.Api.Tmdb;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Filmoteca.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TmdbController(TmdbClient tmdb, FilmotecaContext db, ILogger<TmdbController> logger) : ControllerBase
{
    // GET api/tmdb/buscar?termo=matrix&pagina=1
    [HttpGet("buscar")]
    public async Task<ActionResult<TmdbBuscaRespostaDto>> Buscar(
        [FromQuery, Required, MinLength(2, ErrorMessage = "Digite ao menos 2 caracteres.")] string termo,
        [FromQuery, Range(1, 500)] int pagina = 1,
        CancellationToken ct = default)
    {
        TmdbPaginaBusca resultado;
        try
        {
            resultado = await tmdb.BuscarAsync(termo, pagina, ct);
        }
        catch (Exception ex) when (FalhaDoTmdb(ex, ct))
        {
            logger.LogError(ex, "Falha ao buscar '{Termo}' no TMDB", termo);
            return Problem(statusCode: 502, title: "Não foi possível consultar o TMDB agora.");
        }

        var filmes = resultado.Results ?? [];

        // Marca quais resultados já estão na sua filmoteca (uma consulta só ao banco)
        var ids = filmes.Select(f => (int?)f.Id).ToList();
        var jaCadastrados = await db.Filmes
            .Where(f => ids.Contains(f.TmdbId))
            .Select(f => f.TmdbId!.Value)
            .ToListAsync(ct);

        var resposta = new TmdbBuscaRespostaDto(
            resultado.Page,
            resultado.TotalPages,
            resultado.TotalResults,
            filmes.Select(f => new TmdbResultadoDto(
                f.Id,
                f.Title,
                f.OriginalTitle,
                TmdbClient.ExtrairAno(f.ReleaseDate),
                f.Overview,
                tmdb.MontarPosterUrl(f.PosterPath),
                jaCadastrados.Contains(f.Id))).ToList());

        return Ok(resposta);
    }

    // POST api/tmdb/importar/603?status=Assistido
    [HttpPost("importar/{tmdbId:int}")]
    public async Task<ActionResult<FilmeRespostaDto>> Importar(
        int tmdbId,
        [FromQuery] StatusFilme status = StatusFilme.QueroAssistir,
        CancellationToken ct = default)
    {
        var existente = await db.Filmes.AsNoTracking().FirstOrDefaultAsync(f => f.TmdbId == tmdbId, ct);
        if (existente is not null)
            return Conflict(new { mensagem = "Este filme já está na sua filmoteca.", id = existente.Id });

        TmdbFilmeDetalhe? detalhe;
        try
        {
            detalhe = await tmdb.ObterDetalheAsync(tmdbId, ct);
        }
        catch (Exception ex) when (FalhaDoTmdb(ex, ct))
        {
            logger.LogError(ex, "Falha ao obter o filme {TmdbId} no TMDB", tmdbId);
            return Problem(statusCode: 502, title: "Não foi possível consultar o TMDB agora.");
        }

        if (detalhe is null)
            return NotFound(new { mensagem = "Filme não encontrado no TMDB." });

        var filme = new Filme
        {
            TmdbId = detalhe.Id,
            Titulo = detalhe.Title,
            TituloOriginal = detalhe.OriginalTitle,
            Ano = TmdbClient.ExtrairAno(detalhe.ReleaseDate),
            Sinopse = detalhe.Overview,
            PosterPath = detalhe.PosterPath,
            Generos = detalhe.Genres?.Select(g => g.Name).ToList() ?? [],
            Status = status,
            DataAssistido = status == StatusFilme.Assistido ? DateOnly.FromDateTime(DateTime.Today) : null
        };

        db.Filmes.Add(filme);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(FilmesController.ObterPorId), "Filmes",
            new { id = filme.Id }, filme.ParaResposta());
    }

    // Erro de rede/timeout do TMDB (e não cancelamento feito pelo próprio usuário)
    private static bool FalhaDoTmdb(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested);
}
