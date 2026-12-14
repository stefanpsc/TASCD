using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cursuri.Controllers;

public class AccountController(IConfiguration configuration) : Controller
{
    // Nu mai există formular: "Log in" trimite browserul la Keycloak, care cere parola (și, eventual, codul OTP).
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        // Doar adrese locale: altfel ?returnUrl=https://site-strain ar face din platformă un open redirect.
        var redirectUri = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Home");
        return Challenge(new AuthenticationProperties { RedirectUri = redirectUri },
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    [Authorize]
    public IActionResult Me()
    {
        return View(User.Claims);
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    // Aici ajunge cine s-a autentificat în Keycloak, dar nu are cont pe platformă (vezi OnTokenValidated).
    public IActionResult NoAccount()
    {
        // Platforma nu a creat nicio sesiune, deci nu are id_token pentru logout. Trimitem browserul la endpoint-ul
        // de logout al Keycloak cu client_id: Keycloak cere o confirmare, apoi revine pe platformă.
        var authority = configuration["Keycloak:Authority"]!.TrimEnd('/');
        var clientId = configuration["Keycloak:ClientId"];
        // Singura adresă de revenire înregistrată la client; fără "state", handler-ul OIDC trimite apoi la "/".
        var back = $"{Request.Scheme}://{Request.Host}/signout-callback-oidc";
        ViewData["KeycloakLogout"] =
            $"{authority}/protocol/openid-connect/logout?client_id={Uri.EscapeDataString(clientId!)}" +
            $"&post_logout_redirect_uri={Uri.EscapeDataString(back)}";
        return View();
    }

    // Iese din ambele: cookie-ul platformei și sesiunea Keycloak (RP-initiated logout, cu id_token_hint din cookie).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        return SignOut(new AuthenticationProperties { RedirectUri = Url.Action("Index", "Home") },
            CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme);
    }
}
