namespace Filmoteca.Api.Dtos;

public record EstatisticasDto(
    int TotalFilmes,
    int TotalAssistidos,
    int TotalQueroAssistir,
    double? NotaMedia,
    List<ContagemNotaDto> DistribuicaoNotas,
    List<GeneroEstatisticaDto> TopGeneros,
    List<MesEstatisticaDto> AssistidosPorMes,
    FilmeResumoDto? UltimoAssistido);

public record ContagemNotaDto(int Nota, int Quantidade);

public record GeneroEstatisticaDto(string Genero, int Quantidade, double? NotaMedia);

public record MesEstatisticaDto(string Mes, int Quantidade); // Mes no formato "2026-12"

public record FilmeResumoDto(int Id, string Titulo, string? PosterPath, int? Nota, DateOnly? DataAssistido);
