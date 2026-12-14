using System.Net.Http.Json;
using Filmoteca.Api.Dtos;
using Filmoteca.Api.Models;
using Filmoteca.Api.Tests.Infra;
using Xunit;

namespace Filmoteca.Api.Tests;

public class EstatisticasApiTests : TesteDeApi
{
    [Fact]
    public async Task Obter_CalculaTotaisMediaEGeneros()
    {
        await CriarFilmeAsync("A", StatusFilme.Assistido, 5, ["Drama"]);
        await CriarFilmeAsync("B", StatusFilme.Assistido, 3, ["Drama", "Crime"]);
        await CriarFilmeAsync("C"); // quero assistir: não entra na média nem nos gêneros

        var estatisticas = await Client.GetFromJsonAsync<EstatisticasDto>("/api/estatisticas");

        Assert.NotNull(estatisticas);
        Assert.Equal(3, estatisticas.TotalFilmes);
        Assert.Equal(2, estatisticas.TotalAssistidos);
        Assert.Equal(1, estatisticas.TotalQueroAssistir);
        Assert.Equal(4.0, estatisticas.NotaMedia);

        Assert.Equal(1, estatisticas.DistribuicaoNotas.Single(n => n.Nota == 5).Quantidade);
        Assert.Equal(0, estatisticas.DistribuicaoNotas.Single(n => n.Nota == 1).Quantidade);

        var topo = estatisticas.TopGeneros.First();
        Assert.Equal("Drama", topo.Genero);
        Assert.Equal(2, topo.Quantidade);
        Assert.Equal(4.0, topo.NotaMedia);

        Assert.Equal(12, estatisticas.AssistidosPorMes.Count); // sempre 12 meses, mesmo vazios
    }

    [Fact]
    public async Task Obter_FilmotecaVazia_RetornaZerosSemMedia()
    {
        var estatisticas = await Client.GetFromJsonAsync<EstatisticasDto>("/api/estatisticas");

        Assert.NotNull(estatisticas);
        Assert.Equal(0, estatisticas.TotalFilmes);
        Assert.Null(estatisticas.NotaMedia);
        Assert.Null(estatisticas.UltimoAssistido);
    }
}
