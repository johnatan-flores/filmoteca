using Filmoteca.Api.Data;
using Filmoteca.Api.Tmdb;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Filmoteca.Api.Tests.Infra;

// Sobe a API inteira em memória, com banco SQLite próprio e TMDB falso
public class FilmotecaApiFactory : WebApplicationFactory<Program>
{
    public const string SenhaAdmin = "senha-de-teste-123";

    private readonly string _arquivoBanco =
        Path.Combine(Path.GetTempPath(), $"filmoteca-testes-{Guid.NewGuid():N}.db");

    public TmdbFalso Tmdb { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Tmdb:Token"] = "token-de-teste",
            ["Admin:Senha"] = SenhaAdmin
        }));

        builder.ConfigureTestServices(services =>
        {
            // Troca o Postgres de produção por um SQLite temporário: testes rápidos e sem servidor de banco
            services.RemoveAll<DbContextOptions<FilmotecaContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<FilmotecaContext>>();
            services.AddDbContext<FilmotecaContext>(o => o.UseSqlite($"Data Source={_arquivoBanco}"));

            // Mantém o TmdbClient real, trocando só quem faz a chamada HTTP
            services.AddHttpClient<TmdbClient>().ConfigurePrimaryHttpMessageHandler(() => Tmdb);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Cria as tabelas a partir do modelo (as migrations agora são específicas do Postgres)
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<FilmotecaContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        SqliteConnection.ClearAllPools();
        foreach (var arquivo in new[] { _arquivoBanco, _arquivoBanco + "-wal", _arquivoBanco + "-shm" })
        {
            if (File.Exists(arquivo)) File.Delete(arquivo);
        }
    }
}
