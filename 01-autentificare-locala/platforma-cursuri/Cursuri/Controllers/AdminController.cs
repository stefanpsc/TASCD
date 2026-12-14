using Cursuri.Models;
using Cursuri.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cursuri.Controllers;

// Pagina Users este doar pentru citire: conturile, rolurile și parolele se administrează în consola Keycloak.
// Autorizarea rămâne aici: rolul "administrator" vine acum din token (rolul de client cursuri:administrator).
[Authorize(Roles = "administrator")]
public class AdminController(IPlatformRegistry platform, LoginActivity activity) : Controller
{
    public IActionResult Users()
    {
        var rows = platform.GetAll()
            .Select(account => new UserRow(account, activity.Find(account.IdentifierIn(Contexts.Cursuri)!)))
            .ToList();
        return View(rows);
    }
}
