using System.Text.Json.Serialization;

namespace Filmoteca.Api.Models;

// O atributo vale em qualquer lugar: API, documentação e testes
[JsonConverter(typeof(JsonStringEnumConverter<StatusFilme>))]
public enum StatusFilme
{
    QueroAssistir = 0,
    Assistido = 1
}
