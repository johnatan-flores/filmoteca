using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Filmoteca.Api.Auth;
using Filmoteca.Api.Data;
using Filmoteca.Api.Tmdb;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Servers = [new() { Url = "/" }];
        return Task.CompletedTask;
    });
});

builder.Services.AddDbContext<FilmotecaContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Filmoteca")
        ?? throw new InvalidOperationException("Connection string Filmoteca não configurada (ConnectionStrings__Filmoteca).")));

// ---------- TMDB ----------
builder.Services.AddOptions<TmdbOptions>()
    .Bind(builder.Configuration.GetSection(TmdbOptions.Secao))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Token),
        "Token do TMDB não configurado. Defina a variável de ambiente TMDB__TOKEN.")
    .ValidateOnStart();

builder.Services.AddHttpClient<TmdbClient>((sp, http) =>
{
    var opt = sp.GetRequiredService<IOptions<TmdbOptions>>().Value;
    http.BaseAddress = new Uri(opt.BaseUrl);
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", opt.Token);
    http.Timeout = TimeSpan.FromSeconds(10);
});

// ---------- Admin: senha via segredo + fail fast ----------
builder.Services.AddOptions<AdminOptions>()
    .Bind(builder.Configuration.GetSection(AdminOptions.Secao))
    .Validate(o => o.Senha.Length >= 12,
        "Senha de administrador não configurada (mínimo 12 caracteres). Defina Admin:Senha (ADMIN__SENHA).")
    .ValidateOnStart();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "filmoteca.admin";
        o.Cookie.HttpOnly = true;                       // JavaScript não lê o cookie (proteção contra XSS)
        o.Cookie.SameSite = SameSiteMode.Strict;        // não é enviado a partir de outros sites (proteção contra CSRF)
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // em produção (HTTPS) vira Secure
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;

        // API responde com status HTTP, sem redirecionar para uma "página de login"
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

// Máximo de 5 tentativas de login por minuto, por IP
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Torna a classe Program visível para o projeto de testes (WebApplicationFactory<Program>)
public partial class Program { }
