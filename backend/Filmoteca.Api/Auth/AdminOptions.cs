namespace Filmoteca.Api.Auth;

// A senha vem de segredo (user-secrets em dev, variável ADMIN__SENHA em produção)
public class AdminOptions
{
    public const string Secao = "Admin";
    public string Senha { get; set; } = string.Empty;
}
