using System.ComponentModel.DataAnnotations;
using Filmoteca.Api.Models;

namespace Filmoteca.Api.Dtos;

// Entrada para cadastrar (POST) e atualizar (PUT)
public record FilmeEntradaDto : IValidatableObject
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(200, ErrorMessage = "O título deve ter no máximo 200 caracteres.")]
    public string Titulo { get; init; } = string.Empty;

    [StringLength(200, ErrorMessage = "O título original deve ter no máximo 200 caracteres.")]
    public string? TituloOriginal { get; init; }

    [Range(1888, 2100, ErrorMessage = "Ano inválido.")]
    public int? Ano { get; init; }

    public string? Sinopse { get; init; }
    public string? PosterPath { get; init; }
    public List<string> Generos { get; init; } = [];
    public int? TmdbId { get; init; }

    public StatusFilme Status { get; init; } = StatusFilme.QueroAssistir;

    [Range(1, 5, ErrorMessage = "A nota deve ser de 1 a 5.")]
    public int? Nota { get; init; }

    [StringLength(2000, ErrorMessage = "A review deve ter no máximo 2000 caracteres.")]
    public string? Review { get; init; }

    public DateOnly? DataAssistido { get; init; }

    // Regras que envolvem mais de um campo
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Status == StatusFilme.QueroAssistir && (Nota is not null || DataAssistido is not null))
            yield return new ValidationResult(
                "Filmes em 'QueroAssistir' não podem ter nota nem data em que foram assistidos.",
                [nameof(Nota), nameof(DataAssistido)]);

        if (DataAssistido > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult(
                "A data em que foi assistido não pode estar no futuro.",
                [nameof(DataAssistido)]);
    }
}

// Entrada do atalho "marcar como assistido"
public record MarcarAssistidoDto
{
    [Range(1, 5, ErrorMessage = "A nota deve ser de 1 a 5.")]
    public int? Nota { get; init; }

    [StringLength(2000, ErrorMessage = "A review deve ter no máximo 2000 caracteres.")]
    public string? Review { get; init; }

    public DateOnly? DataAssistido { get; init; }
}

// Saída: o que a API devolve
public record FilmeRespostaDto(
    int Id,
    int? TmdbId,
    string Titulo,
    string? TituloOriginal,
    int? Ano,
    string? Sinopse,
    string? PosterPath,
    List<string> Generos,
    StatusFilme Status,
    int? Nota,
    string? Review,
    DateOnly? DataAssistido,
    DateTime CriadoEm,
    DateTime AtualizadoEm);
