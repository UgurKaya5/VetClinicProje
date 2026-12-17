using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Security;

/// <summary>
/// MCP uç noktası (/mcp) için Authorization: Bearer &lt;token&gt; başlığını doğrulayan özel kimlik doğrulama işleyicisi.
/// </summary>
public class McpTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpToken";
    public const string PolicyName = "McpPolicy";
    private const string BearerOneki = "Bearer ";

    public McpTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authBasligi = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authBasligi)
            || !authBasligi.StartsWith(BearerOneki, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var duzAnahtar = authBasligi[BearerOneki.Length..].Trim();
        if (string.IsNullOrWhiteSpace(duzAnahtar))
        {
            return AuthenticateResult.Fail("Bearer anahtarı boş olamaz.");
        }

        var tokenService = Context.RequestServices.GetRequiredService<IMcpTokenService>();
        var kullanici = await tokenService.DogrulaAsync(duzAnahtar, Context.RequestAborted);
        if (kullanici is null)
        {
            return AuthenticateResult.Fail("Geçersiz, süresi dolmuş veya iptal edilmiş MCP erişim anahtarı.");
        }

        var talepler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.KullaniciId),
            new(ClaimTypes.Name, kullanici.Eposta),
            new(ClaimTypes.Email, kullanici.Eposta)
        };

        foreach (var rol in kullanici.Roller)
        {
            talepler.Add(new Claim(ClaimTypes.Role, rol));
        }

        var kimlik = new ClaimsIdentity(talepler, Scheme.Name);
        var principal = new ClaimsPrincipal(kimlik);
        var bilet = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(bilet);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer realm=\"PatiCan MCP\"";
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
