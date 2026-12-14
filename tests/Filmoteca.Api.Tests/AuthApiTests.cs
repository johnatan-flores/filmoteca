using System.Net;
using System.Net.Http.Json;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Tests.Infra;
using Xunit;

namespace Filmoteca.Api.Tests;

public class AuthApiTests : TesteDeApi
{
    [Fact]
    public async Task Visitante_PodeVerAFilmotecaEAsEstatisticas()
    {
        await CriarFilmeAsync("Matrix");

        var lista = await Anonimo.GetAsync("/api/filmes");
        var estatisticas = await Anonimo.GetAsync("/api/estatisticas");

        Assert.Equal(HttpStatusCode.OK, lista.StatusCode);
        Assert.Equal(HttpStatusCode.OK, estatisticas.StatusCode);
    }

    [Fact]
    public async Task Visitante_NaoPodeCriarEditarNemRemover()
    {
        var filme = await CriarFilmeAsync("Matrix");

        var criar = await Anonimo.PostAsJsonAsync("/api/filmes", new FilmeEntradaDto { Titulo = "Invasor" });
        var assistir = await Anonimo.PatchAsJsonAsync($"/api/filmes/{filme.Id}/assistir", new { nota = 1 });
        var remover = await Anonimo.DeleteAsync($"/api/filmes/{filme.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, criar.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, assistir.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, remover.StatusCode);
    }

    [Fact]
    public async Task Visitante_NaoPodeUsarOTmdb()
    {
        var resposta = await Anonimo.GetAsync("/api/tmdb/buscar?termo=matrix");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Empty(Factory.Tmdb.Requisicoes); // o token nem chegou a ser usado
    }

    [Fact]
    public async Task Entrar_SenhaErrada_Retorna401()
    {
        var resposta = await Anonimo.PostAsJsonAsync("/api/auth/entrar", new LoginDto { Senha = "senha-errada-123" });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Entrar_MuitasTentativas_Retorna429()
    {
        HttpResponseMessage? ultima = null;
        for (var i = 0; i < 6; i++)
            ultima = await Anonimo.PostAsJsonAsync("/api/auth/entrar", new LoginDto { Senha = "chute-" + i });

        Assert.Equal(HttpStatusCode.TooManyRequests, ultima!.StatusCode);
    }

    [Fact]
    public async Task Sessao_IndicaSeEhAdminESairEncerraASessao()
    {
        var antes = await Client.GetFromJsonAsync<SessaoDto>("/api/auth/sessao");
        var visitante = await Anonimo.GetFromJsonAsync<SessaoDto>("/api/auth/sessao");

        (await Client.PostAsync("/api/auth/sair", null)).EnsureSuccessStatusCode();
        var depois = await Client.GetFromJsonAsync<SessaoDto>("/api/auth/sessao");

        Assert.True(antes!.Admin);
        Assert.False(visitante!.Admin);
        Assert.False(depois!.Admin);
    }
}
