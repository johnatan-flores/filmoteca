using Filmoteca.Api.Data;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Filmoteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EstatisticasController(FilmotecaContext db) : ControllerBase
{
    // GET api/estatisticas
    // Volume de uma filmoteca pessoal é pequeno: carregar e agregar em memória é simples e rápido.
    // Com volume grande, a agregação iria para o banco (GROUP BY).
    [HttpGet]
    public async Task<ActionResult<EstatisticasDto>> Obter(CancellationToken ct)
    {
        var filmes = await db.Filmes.AsNoTracking().ToListAsync(ct);

        var assistidos = filmes.Where(f => f.Status == StatusFilme.Assistido).ToList();

        var distribuicao = Enumerable.Range(1, 5)
            .Select(n => new ContagemNotaDto(n, assistidos.Count(f => f.Nota == n)))
            .ToList();

        var topGeneros = assistidos
            .SelectMany(f => f.Generos.Select(g => (Genero: g, f.Nota)))
            .GroupBy(x => x.Genero, StringComparer.OrdinalIgnoreCase)
            .Select(g => new GeneroEstatisticaDto(g.Key, g.Count(), Media(g.Select(x => x.Nota))))
            .OrderByDescending(g => g.Quantidade)
            .ThenBy(g => g.Genero)
            .Take(10)
            .ToList();

        // Últimos 12 meses, incluindo meses sem nenhum filme (quantidade 0) para o gráfico não ter buracos
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var inicio = new DateOnly(hoje.Year, hoje.Month, 1).AddMonths(-11);

        var porMes = Enumerable.Range(0, 12)
            .Select(i => inicio.AddMonths(i))
            .Select(m => new MesEstatisticaDto(
                $"{m:yyyy-MM}",
                assistidos.Count(f => f.DataAssistido is { } d && d.Year == m.Year && d.Month == m.Month)))
            .ToList();

        var ultimo = assistidos
            .Where(f => f.DataAssistido is not null)
            .OrderByDescending(f => f.DataAssistido)
            .ThenByDescending(f => f.Id)
            .Select(f => new FilmeResumoDto(f.Id, f.Titulo, f.PosterPath, f.Nota, f.DataAssistido))
            .FirstOrDefault();

        return Ok(new EstatisticasDto(
            filmes.Count,
            assistidos.Count,
            filmes.Count - assistidos.Count,
            Media(assistidos.Select(f => f.Nota)),
            distribuicao,
            topGeneros,
            porMes,
            ultimo));
    }

    private static double? Media(IEnumerable<int?> notas)
    {
        var validas = notas.Where(n => n.HasValue).Select(n => n!.Value).ToList();
        return validas.Count == 0 ? null : Math.Round(validas.Average(), 2);
    }
}
