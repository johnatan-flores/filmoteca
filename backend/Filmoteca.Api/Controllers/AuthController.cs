using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Filmoteca.Api.Auth;
using Filmoteca.Api.Dtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Filmoteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IOptions<AdminOptions> admin) : ControllerBase
{
    // POST api/auth/entrar
    [HttpPost("entrar")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<SessaoDto>> Entrar(LoginDto dto)
    {
        if (!SenhaConfere(dto.Senha, admin.Value.Senha))
            return Unauthorized(new { mensagem = "Senha incorreta." });

        var identidade = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, "Admin")],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidade),
            new AuthenticationProperties { IsPersistent = true });

        return Ok(new SessaoDto(true));
    }

    // POST api/auth/sair
    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    // GET api/auth/sessao — o front pergunta "estou logado?"
    [HttpGet("sessao")]
    public SessaoDto Sessao() => new(User.Identity?.IsAuthenticated == true);

    // Compara os hashes em tempo constante: o tempo de resposta não revela quantos caracteres acertaram
    private static bool SenhaConfere(string informada, string esperada) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(informada)),
            SHA256.HashData(Encoding.UTF8.GetBytes(esperada)));
}
