using System.Net.Http.Json;
using System.Text.Json;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;

namespace Filmoteca.Api.Tests.Infra;

// O xUnit cria uma instância nova da classe para CADA teste: cada teste ganha API e banco próprios
public abstract class TesteDeApi : IDisposable
{
    protected readonly FilmotecaApiFactory Factory = new();

    // Client: logado como admin (o cookie de sessão é guardado automaticamente)
    protected readonly HttpClient Client;

    // Anonimo: visitante sem login
    protected readonly HttpClient Anonimo;

    protected TesteDeApi()
    {
        Client = Factory.CreateClient();
        Anonimo = Factory.CreateClient();

        var login = Client.PostAsJsonAsync("/api/auth/entrar",
            new LoginDto { Senha = FilmotecaApiFactory.SenhaAdmin }).GetAwaiter().GetResult();
        login.EnsureSuccessStatusCode();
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
        Anonimo.Dispose();
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
