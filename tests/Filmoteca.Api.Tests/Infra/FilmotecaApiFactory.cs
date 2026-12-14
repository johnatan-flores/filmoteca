using Filmoteca.Api.Data;
using Filmoteca.Api.Tmdb;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Filmoteca.Api.Tests.Infra;

// Sobe a API inteira em memória, com banco próprio e TMDB falso
public class FilmotecaApiFactory : WebApplicationFactory<Program>
{
    private readonly string _arquivoBanco =
        Path.Combine(Path.GetTempPath(), $"filmoteca-testes-{Guid.NewGuid():N}.db");

    public const string SenhaAdmin = "senha-de-teste-123";

    public TmdbFalso Tmdb { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Fonte de configuração adicionada por último: tem prioridade sobre appsettings e variáveis de ambiente
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Filmoteca"] = $"Data Source={_arquivoBanco}",
            ["Tmdb:Token"] = "token-de-teste",
            ["Admin:Senha"] = FilmotecaApiFactory.SenhaAdmin
        }));

        builder.ConfigureTestServices(services =>
        {
            // Mantém o TmdbClient real, trocando só quem faz a chamada HTTP
            services.AddHttpClient<TmdbClient>().ConfigurePrimaryHttpMessageHandler(() => Tmdb);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Cria o banco aplicando as migrations reais (testa as migrations de quebra)
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<FilmotecaContext>().Database.Migrate();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        // Libera o arquivo e apaga o banco temporário (e os arquivos do modo WAL)
        SqliteConnection.ClearAllPools();
        foreach (var arquivo in new[] { _arquivoBanco, _arquivoBanco + "-wal", _arquivoBanco + "-shm" })
        {
            if (File.Exists(arquivo)) File.Delete(arquivo);
        }
    }
}
