using System.Collections.Concurrent;
using System.Security.Claims;

namespace Cursuri.Services;

// Ce a văzut platforma la ultima autentificare a fiecărui cont, de la pornire încoace: rolurile din token
// și momentul autentificării. Este doar o copie, pentru pagina Users; originalul rolurilor este în Keycloak.
public class LoginActivity
{
    private readonly ConcurrentDictionary<string, LastLogin> logins = new();

    public void Record(ClaimsPrincipal user)
    {
        var username = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (username is null)
            return;
        var roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        logins[username] = new LastLogin(roles, DateTimeOffset.Now);
    }

    public LastLogin? Find(string username) => logins.GetValueOrDefault(username);
}

public record LastLogin(IReadOnlyList<string> Roles, DateTimeOffset At);
