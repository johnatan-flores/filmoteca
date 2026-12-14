using Filmoteca.Api.Data;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Filmoteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilmesController(FilmotecaContext db) : ControllerBase
{
    // GET api/filmes?status=Assistido
    [HttpGet]
    public async Task<ActionResult<IEnumerable<FilmeRespostaDto>>> Listar(
        [FromQuery] StatusFilme? status, CancellationToken ct)
    {
        var query = db.Filmes.AsNoTracking();

        if (status is not null)
            query = query.Where(f => f.Status == status);

        var filmes = await query.OrderByDescending(f => f.Id).ToListAsync(ct);
        return Ok(filmes.Select(f => f.ParaResposta()));
    }

    // GET api/filmes/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<FilmeRespostaDto>> ObterPorId(int id, CancellationToken ct)
    {
        var filme = await db.Filmes.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
        return filme is null ? NotFound() : Ok(filme.ParaResposta());
    }

    // POST api/filmes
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
        filme.Nota = dto.Nota;
        filme.Review = dto.Review?.Trim() ?? filme.Review;
        filme.DataAssistido = dto.DataAssistido ?? hoje;
        filme.AtualizadoEm = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return Ok(filme.ParaResposta());
    }

    // DELETE api/filmes/5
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
