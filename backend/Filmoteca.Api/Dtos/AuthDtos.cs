using System.ComponentModel.DataAnnotations;

namespace Filmoteca.Api.Dtos;

public record LoginDto
{
    [Required(ErrorMessage = "Informe a senha.")]
    public string Senha { get; init; } = string.Empty;
}

public record SessaoDto(bool Admin);
