using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Filmoteca.Api.Data;
using Filmoteca.Api.Tmdb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // Enums viram texto no JSON: "Assistido" em vez de 1
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    // Servidor relativo: a documentação funciona em qualquer endereço
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Servers = [new() { Url = "/" }];
        return Task.CompletedTask;
    });
});

builder.Services.AddDbContext<FilmotecaContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Filmoteca")));

// TMDB: configurações tipadas + validação na inicialização (fail fast)
builder.Services.AddOptions<TmdbOptions>()
    .Bind(builder.Configuration.GetSection(TmdbOptions.Secao))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Token),
        "Token do TMDB não configurado. Defina a variável de ambiente TMDB__TOKEN.")
    .ValidateOnStart();

// Typed HttpClient: o .NET gerencia conexões e injeta o TmdbClient onde for pedido
builder.Services.AddHttpClient<TmdbClient>((sp, http) =>
{
    var opt = sp.GetRequiredService<IOptions<TmdbOptions>>().Value;
    http.BaseAddress = new Uri(opt.BaseUrl);
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", opt.Token);
    http.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // interface de testes em /scalar

    // Em desenvolvimento, a raiz "/" redireciona para a documentação
    app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

// Torna a classe Program visível para o projeto de testes (WebApplicationFactory<Program>)
public partial class Program { }
