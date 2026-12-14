using System.Net;
using System.Net.Http.Json;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;
using Filmoteca.Api.Tests.Infra;
using Xunit;

namespace Filmoteca.Api.Tests;

public class FilmesApiTests : TesteDeApi
{
    [Fact]
    public async Task Criar_FilmeValido_Retorna201ComLocationEGenerosNormalizados()
    {
        var resposta = await Client.PostAsJsonAsync("/api/filmes", new FilmeEntradaDto
        {
            Titulo = "Interestelar",
            Ano = 2014,
            Generos = ["Drama", "drama", "  Ficção científica  "]
        });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.NotNull(resposta.Headers.Location);

        var filme = await resposta.Content.ReadFromJsonAsync<FilmeRespostaDto>();
        Assert.NotNull(filme);
        Assert.Equal("Interestelar", filme.Titulo);
        Assert.Equal(StatusFilme.QueroAssistir, filme.Status);
        // Sem duplicados (ignorando maiúsculas) e sem espaços sobrando
        Assert.Equal(new[] { "Drama", "Ficção científica" }, filme.Generos);
    }

    [Fact]
    public async Task Criar_NotaForaDaFaixa_Retorna400ApontandoOCampoNota()
    {
        var resposta = await Client.PostAsJsonAsync("/api/filmes",
            new { titulo = "Teste", status = "Assistido", nota = 7 });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("Nota", await CamposComErroAsync(resposta));
    }

    [Fact]
    public async Task Criar_QueroAssistirComNota_Retorna400()
    {
        var resposta = await Client.PostAsJsonAsync("/api/filmes",
            new { titulo = "Teste", status = "QueroAssistir", nota = 4 });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var campos = await CamposComErroAsync(resposta);
        Assert.Contains("Nota", campos);
        Assert.Contains("DataAssistido", campos);
    }

    [Fact]
    public async Task ObterPorId_Inexistente_Retorna404()
    {
        var resposta = await Client.GetAsync("/api/filmes/9999");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    // Regressão: o PATCH apagava a nota quando ela não era enviada
    [Fact]
    public async Task MarcarComoAssistido_SemEnviarNota_MantemANotaAnterior()
    {
        var filme = await CriarFilmeAsync("Matrix");

        var primeira = await Client.PatchAsJsonAsync($"/api/filmes/{filme.Id}/assistir", new { nota = 5 });
        primeira.EnsureSuccessStatusCode();

        var segunda = await Client.PatchAsJsonAsync($"/api/filmes/{filme.Id}/assistir",
            new { review = "Revi e continua ótimo." });
        var atualizado = await segunda.Content.ReadFromJsonAsync<FilmeRespostaDto>();

        Assert.NotNull(atualizado);
        Assert.Equal(StatusFilme.Assistido, atualizado.Status);
        Assert.Equal(5, atualizado.Nota);
        Assert.Equal("Revi e continua ótimo.", atualizado.Review);
        Assert.NotNull(atualizado.DataAssistido);
    }

    [Fact]
    public async Task Remover_FilmeExistente_Retorna204EDepoisNaoEncontra()
    {
        var filme = await CriarFilmeAsync("Para remover");

        var remocao = await Client.DeleteAsync($"/api/filmes/{filme.Id}");
        var busca = await Client.GetAsync($"/api/filmes/{filme.Id}");

        Assert.Equal(HttpStatusCode.NoContent, remocao.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, busca.StatusCode);
    }

    [Fact]
    public async Task Listar_FiltraPorGeneroEOrdenaPorNota()
    {
        await CriarFilmeAsync("Batman", StatusFilme.Assistido, 4, ["Ação", "Crime"]);
        await CriarFilmeAsync("Matrix", StatusFilme.Assistido, 5, ["Ação", "Ficção científica"]);
        await CriarFilmeAsync("Amélie", StatusFilme.Assistido, 5, ["Comédia"]);

        var pagina = await Client.GetFromJsonAsync<PaginaDto<FilmeRespostaDto>>(
            "/api/filmes?genero=ação&ordenarPor=Nota&direcao=Desc");

        Assert.NotNull(pagina);
        Assert.Equal(2, pagina.TotalItens);
        Assert.Equal(new[] { "Matrix", "Batman" }, pagina.Itens.Select(f => f.Titulo));
    }

    [Fact]
    public async Task Listar_Paginacao_RetornaTotaisEItensDaPagina()
    {
        for (var i = 1; i <= 5; i++)
            await CriarFilmeAsync($"Filme {i}");

        var pagina = await Client.GetFromJsonAsync<PaginaDto<FilmeRespostaDto>>(
            "/api/filmes?tamanhoPagina=2&pagina=3");

        Assert.NotNull(pagina);
        Assert.Equal(5, pagina.TotalItens);
        Assert.Equal(3, pagina.TotalPaginas);
        Assert.Single(pagina.Itens);
    }

    [Fact]
    public async Task Listar_AnoInicialMaiorQueFinal_Retorna400()
    {
        var resposta = await Client.GetAsync("/api/filmes?anoDe=2010&anoAte=2000");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
