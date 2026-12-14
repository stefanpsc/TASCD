using System.Security.Claims;
using Cursuri.Models;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Cursuri.Services;

// Singurul loc în care un cont al platformei devine identitatea sesiunii (un ClaimsPrincipal).
public static class UserPrincipal
{
    // token: principalul construit din ID token-ul Keycloak (claim-uri cu numele originale, issuer = realm-ul).
    public static ClaimsPrincipal Create(IdentityRecord account, ClaimsPrincipal token)
    {
        // Ce afirmă platforma despre cont: issuer Cursuri.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.IdentifierIn(Contexts.Cursuri)!, ClaimValueTypes.String, Contexts.Cursuri),
            new(ClaimTypes.Name, account.Attribute("nume")!, ClaimValueTypes.String, Contexts.Cursuri),
        };

        var matricol = account.IdentifierIn(Contexts.Secretariat);
        if (matricol is not null)
            claims.Add(new Claim("matricol", matricol, ClaimValueTypes.String, Contexts.Cursuri));

        // Ce afirmă Keycloak: identificatorul persoanei în realm și rolurile clientului "cursuri".
        // Le copiem păstrând issuer-ul din token, ca pagina "Who am I" să arate de unde vin.
        if (token.FindFirst("sub") is { } sub)
            claims.Add(new Claim("sub", sub.Value, ClaimValueTypes.String, sub.Issuer));

        foreach (var role in token.FindAll("roles"))
            claims.Add(new Claim(ClaimTypes.Role, role.Value, ClaimValueTypes.String, role.Issuer));

        var identity = new ClaimsIdentity(claims, OpenIdConnectDefaults.AuthenticationScheme,
            ClaimTypes.Name, ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }
}
