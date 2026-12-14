using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Filmoteca.Api.Models;

namespace Filmoteca.Api.Dtos;

[JsonConverter(typeof(JsonStringEnumConverter<OrdenacaoFilmes>))]
public enum OrdenacaoFilmes { Recentes, Titulo, Ano, Nota, DataAssistido }

[JsonConverter(typeof(JsonStringEnumConverter<DirecaoOrdenacao>))]
public enum DirecaoOrdenacao { Asc, Desc }

// Todos opcionais (nullable): parâmetro vazio vira "sem filtro", não erro
public record FiltroFilmesDto : IValidatableObject
{
    public StatusFilme? Status { get; init; }

    [StringLength(100)]
    public string? Termo { get; init; }

    [StringLength(50)]
    public string? Genero { get; init; }

    [Range(1888, 2100, ErrorMessage = "Ano inválido.")]
    public int? AnoDe { get; init; }

    [Range(1888, 2100, ErrorMessage = "Ano inválido.")]
    public int? AnoAte { get; init; }

    [Range(1, 5, ErrorMessage = "A nota mínima deve ser de 1 a 5.")]
    public int? NotaMinima { get; init; }

    public OrdenacaoFilmes? OrdenarPor { get; init; }
    public DirecaoOrdenacao? Direcao { get; init; }

    [Range(1, 10_000, ErrorMessage = "Página inválida.")]
    public int? Pagina { get; init; }

    [Range(1, 100, ErrorMessage = "O tamanho da página deve ser de 1 a 100.")]
    public int? TamanhoPagina { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (AnoDe > AnoAte)
            yield return new ValidationResult(
                "O ano inicial não pode ser maior que o final.", [nameof(AnoDe), nameof(AnoAte)]);
    }
}
