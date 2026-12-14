using System.Net;
using System.Net.Http.Json;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;
using Filmoteca.Api.Tests.Infra;
using Xunit;

namespace Filmoteca.Api.Tests;

public class TmdbApiTests : TesteDeApi
{
    [Fact]
    public async Task Buscar_MapeiaOResultadoEEnviaOToken()
    {
        var busca = await Client.GetFromJsonAsync<TmdbBuscaRespostaDto>("/api/tmdb/buscar?termo=matrix");

        Assert.NotNull(busca);
        var filme = Assert.Single(busca.Resultados);
        Assert.Equal(603, filme.TmdbId);
        Assert.Equal("Matrix", filme.Titulo);
        Assert.Equal(1999, filme.Ano);
        Assert.Equal("https://image.tmdb.org/t/p/w342/matrix.jpg", filme.PosterUrl);
        Assert.False(filme.JaCadastrado);

        // Confere o que a API enviou ao TMDB
        var requisicao = Assert.Single(Factory.Tmdb.Requisicoes);
        Assert.Equal("Bearer", requisicao.Headers.Authorization?.Scheme);
        Assert.Equal("token-de-teste", requisicao.Headers.Authorization?.Parameter);
        Assert.Contains("query=matrix", requisicao.RequestUri!.Query);
    }

    [Fact]
    public async Task Buscar_TermoCurto_Retorna400()
    {
        var resposta = await Client.GetAsync("/api/tmdb/buscar?termo=a");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Empty(Factory.Tmdb.Requisicoes); // nem chegou a chamar o TMDB
    }

    [Fact]
    public async Task Importar_FilmeExistenteNoTmdb_Retorna201ComDadosEGeneros()
    {
        var resposta = await Client.PostAsync("/api/tmdb/importar/603?status=Assistido", null);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var filme = await resposta.Content.ReadFromJsonAsync<FilmeRespostaDto>();
        Assert.NotNull(filme);
        Assert.Equal(603, filme.TmdbId);
        Assert.Equal("The Matrix", filme.TituloOriginal);
        Assert.Equal(1999, filme.Ano);
        Assert.Equal(new[] { "Ação", "Ficção científica" }, filme.Generos);
        Assert.Equal(StatusFilme.Assistido, filme.Status);
        Assert.NotNull(filme.DataAssistido);
    }

    [Fact]
    public async Task Importar_Duplicado_Retorna409EBuscaMarcaComoCadastrado()
    {
        (await Client.PostAsync("/api/tmdb/importar/603", null)).EnsureSuccessStatusCode();

        var duplicado = await Client.PostAsync("/api/tmdb/importar/603", null);
        var busca = await Client.GetFromJsonAsync<TmdbBuscaRespostaDto>("/api/tmdb/buscar?termo=matrix");

        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);
        Assert.True(Assert.Single(busca!.Resultados).JaCadastrado);
    }

    [Fact]
    public async Task Importar_FilmeInexistenteNoTmdb_Retorna404()
    {
        var resposta = await Client.PostAsync("/api/tmdb/importar/999", null);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Buscar_TmdbForaDoAr_Retorna502()
    {
        Factory.Tmdb.ForaDoAr = true;

        var resposta = await Client.GetAsync("/api/tmdb/buscar?termo=matrix");

        Assert.Equal(HttpStatusCode.BadGateway, resposta.StatusCode);
    }
}
