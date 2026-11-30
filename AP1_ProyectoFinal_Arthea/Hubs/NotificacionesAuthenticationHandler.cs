using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace AP1_ProyectoFinal_Arthea.Hubs;

public class NotificacionesAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IDataProtectionProvider protectionProvider) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var encabezado = Request.Headers.Authorization.ToString();

        if (!encabezado.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        try
        {
            var token = encabezado.Substring(7);
            var protector = protectionProvider.CreateProtector("Arthea.Notificaciones").ToTimeLimitedDataProtector();
            var usuarioId = protector.Unprotect(token);

            var claims = new[] { new Claim(ClaimTypes.NameIdentifier, usuarioId) };
            var identidad = new ClaimsIdentity(claims, Scheme.Name);
            var usuario = new ClaimsPrincipal(identidad);

            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(usuario, Scheme.Name)));
        }
        catch
        {
            return Task.FromResult(AuthenticateResult.Fail("Token de notificaciones inválido"));
        }
    }
}
