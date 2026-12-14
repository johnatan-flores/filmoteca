using System.Net.Http.Json;
using System.Text.Json;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;

namespace Filmoteca.Api.Tests.Infra;

// O xUnit cria uma instância nova da classe para CADA teste: cada teste ganha API e banco próprios
public abstract class TesteDeApi : IDisposable
{
    protected readonly FilmotecaApiFactory Factory = new();
    protected readonly HttpClient Client;

    protected TesteDeApi()
    {
        Client = Factory.CreateClient();
    }

    protected async Task<FilmeRespostaDto> CriarFilmeAsync(
        string titulo,
        StatusFilme status = StatusFilme.QueroAssistir,
        int? nota = null,
        List<string>? generos = null)
    {
        var resposta = await Client.PostAsJsonAsync("/api/filmes", new FilmeEntradaDto
        {
            Titulo = titulo,
            Status = status,
            Nota = nota,
            Generos = generos ?? []
        });

        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<FilmeRespostaDto>())!;
    }

    // Lê os nomes dos campos com erro de um ProblemDetails de validação
    protected static async Task<List<string>> CamposComErroAsync(HttpResponseMessage resposta)
    {
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("errors").EnumerateObject().Select(p => p.Name).ToList();
    }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
