using Cursuri.Services;

namespace Cursuri.Models;

// Un rând din pagina Users: contul platformei și, dacă s-a autentificat de la pornire, ce a adus ultimul token.
public record UserRow(IdentityRecord Account, LastLogin? LastLogin);
