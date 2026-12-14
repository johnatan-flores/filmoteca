using Filmoteca.Api.Data;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Filmoteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilmesController(FilmotecaContext db) : ControllerBase
{
    // GET api/filmes?termo=matrix&genero=Ação&ordenarPor=Nota&direcao=Desc&pagina=1
    [HttpGet]
    public async Task<ActionResult<PaginaDto<FilmeRespostaDto>>> Listar(
        [FromQuery] FiltroFilmesDto filtro, CancellationToken ct)
    {
        var pagina = filtro.Pagina ?? 1;
        var tamanho = filtro.TamanhoPagina ?? 20;

        var query = db.Filmes.AsNoTracking().AsQueryable();

        if (filtro.Status is not null)
            query = query.Where(f => f.Status == filtro.Status);

        if (!string.IsNullOrWhiteSpace(filtro.Termo))
        {
            // ToLower dos dois lados: busca sem diferenciar maiúsculas, igual no Postgres e no SQLite
            var termo = filtro.Termo.Trim().ToLower();
            query = query.Where(f =>
                f.Titulo.ToLower().Contains(termo) ||
                (f.TituloOriginal != null && f.TituloOriginal.ToLower().Contains(termo)));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Genero))
        {
            var genero = filtro.Genero.Trim().ToLower();
            query = query.Where(f => f.Generos.Any(g => g.ToLower() == genero));
        }

        if (filtro.AnoDe is not null)
            query = query.Where(f => f.Ano >= filtro.AnoDe);

        if (filtro.AnoAte is not null)
            query = query.Where(f => f.Ano <= filtro.AnoAte);

        if (filtro.NotaMinima is not null)
            query = query.Where(f => f.Nota >= filtro.NotaMinima);

        var desc = (filtro.Direcao ?? DirecaoOrdenacao.Desc) == DirecaoOrdenacao.Desc;

        // "campo == null" primeiro: valores vazios sempre no fim (o Postgres colocaria NULL no topo em DESC)
        var ordenada = (filtro.OrdenarPor ?? OrdenacaoFilmes.Recentes) switch
        {
            OrdenacaoFilmes.Titulo => desc ? query.OrderByDescending(f => f.Titulo) : query.OrderBy(f => f.Titulo),
            OrdenacaoFilmes.Ano => desc
                ? query.OrderBy(f => f.Ano == null).ThenByDescending(f => f.Ano)
                : query.OrderBy(f => f.Ano == null).ThenBy(f => f.Ano),
            OrdenacaoFilmes.Nota => desc
                ? query.OrderBy(f => f.Nota == null).ThenByDescending(f => f.Nota)
                : query.OrderBy(f => f.Nota == null).ThenBy(f => f.Nota),
            OrdenacaoFilmes.DataAssistido => desc
                ? query.OrderBy(f => f.DataAssistido == null).ThenByDescending(f => f.DataAssistido)
                : query.OrderBy(f => f.DataAssistido == null).ThenBy(f => f.DataAssistido),
            _ => desc ? query.OrderByDescending(f => f.Id) : query.OrderBy(f => f.Id)
        };

        var total = await query.CountAsync(ct);
        var filmes = await ordenada.ThenBy(f => f.Id)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .ToListAsync(ct);

        return Ok(new PaginaDto<FilmeRespostaDto>(
            filmes.Select(f => f.ParaResposta()).ToList(),
            pagina,
            tamanho,
            total,
            (int)Math.Ceiling(total / (double)tamanho)));
    }

    // GET api/filmes/generos
    [HttpGet("generos")]
    public async Task<ActionResult<IEnumerable<string>>> ListarGeneros(CancellationToken ct)
    {
        var listas = await db.Filmes.AsNoTracking().Select(f => f.Generos).ToListAsync(ct);

        return Ok(listas
            .SelectMany(g => g)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList());
    }

    // GET api/filmes/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<FilmeRespostaDto>> ObterPorId(int id, CancellationToken ct)
    {
        var filme = await db.Filmes.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
        return filme is null ? NotFound() : Ok(filme.ParaResposta());
    }

    // POST api/filmes
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<FilmeRespostaDto>> Criar(FilmeEntradaDto dto, CancellationToken ct)
    {
        if (await TmdbIdJaExiste(dto.TmdbId, idIgnorado: null, ct))
            return Conflict(new { mensagem = "Este filme do TMDB já está cadastrado." });

        var filme = dto.ParaEntidade();
        db.Filmes.Add(filme);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(ObterPorId), new { id = filme.Id }, filme.ParaResposta());
    }

    // PUT api/filmes/5
    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<FilmeRespostaDto>> Atualizar(int id, FilmeEntradaDto dto, CancellationToken ct)
    {
        var filme = await db.Filmes.FindAsync([id], ct);
        if (filme is null) return NotFound();

        if (await TmdbIdJaExiste(dto.TmdbId, idIgnorado: id, ct))
            return Conflict(new { mensagem = "Este filme do TMDB já está cadastrado." });

        dto.AplicarEm(filme);
        await db.SaveChangesAsync(ct);

        return Ok(filme.ParaResposta());
    }

    // PATCH api/filmes/5/assistir
    [Authorize]
    [HttpPatch("{id:int}/assistir")]
    public async Task<ActionResult<FilmeRespostaDto>> MarcarComoAssistido(
        int id, MarcarAssistidoDto dto, CancellationToken ct)
    {
        var filme = await db.Filmes.FindAsync([id], ct);
        if (filme is null) return NotFound();

        var hoje = DateOnly.FromDateTime(DateTime.Today);
        if (dto.DataAssistido > hoje)
        {
            ModelState.AddModelError(nameof(dto.DataAssistido), "A data em que foi assistido não pode estar no futuro.");
            return ValidationProblem(ModelState);
        }

        filme.Status = StatusFilme.Assistido;
        filme.Nota = dto.Nota ?? filme.Nota;   // PATCH: null = manter o valor atual
        filme.Review = dto.Review?.Trim() ?? filme.Review;
        filme.DataAssistido = dto.DataAssistido ?? hoje;
        filme.AtualizadoEm = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return Ok(filme.ParaResposta());
    }

    // DELETE api/filmes/5
    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remover(int id, CancellationToken ct)
    {
        var filme = await db.Filmes.FindAsync([id], ct);
        if (filme is null) return NotFound();

        db.Filmes.Remove(filme);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private Task<bool> TmdbIdJaExiste(int? tmdbId, int? idIgnorado, CancellationToken ct) =>
        tmdbId is null
            ? Task.FromResult(false)
            : db.Filmes.AnyAsync(f => f.TmdbId == tmdbId && f.Id != idIgnorado, ct);
}
