using System.Text.Json.Serialization;
using Filmoteca.Api.Data;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // Enums viram texto no JSON: "Assistido" em vez de 1
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    // Servidor relativo: a documentação funciona em qualquer endereço
    // (localhost, Codespaces, deploy), sem URL fixa
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Servers = [new() { Url = "/" }];
        return Task.CompletedTask;
    });
});

builder.Services.AddDbContext<FilmotecaContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Filmoteca")));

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