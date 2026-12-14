using Cursuri.Models;

namespace Cursuri.Services;

// Conturile platformei. Nu mai conțin parole și nici roluri: cine este persoana și ce rol are decide Keycloak.
// Platforma păstrează doar ce îi este propriu: numele de utilizator pe platformă, numele afișat și, pentru
// studenți, matricolul cu care contul este găsit la autentificare.
public class InMemoryPlatformRegistry : IPlatformRegistry
{
    // Lista nu se mai schimbă după pornire (nu mai există Register, schimbarea rolului sau ștergerea), deci
    // citirea simultană din mai multe cereri este sigură fără zăvor.
    private readonly IReadOnlyList<IdentityRecord> accounts =
    [
        Account("ana.popescu", "Ana Popescu", "S2026001"),
        Account("mihai.dumitrescu", "Mihai Dumitrescu", "S2026002"),
        Account("elena.dumitru", "Elena Dumitru", "S2024017"),
        Account("andreea.vasile", "Andreea Vasile", null),
        Account("victor.neagu", "Victor Neagu", null),
        Account("ioana.marin", "Ioana Marin", null),
    ];

    public IReadOnlyList<IdentityRecord> GetAll() => accounts;

    public IdentityRecord? FindByUsername(string username) =>
        accounts.FirstOrDefault(a => a.IdentifierIn(Contexts.Cursuri) == username);

    // Studenții sunt găsiți după matricol: identificatorul lor în contextul Secretariat, pe care îl poartă și
    // token-ul Keycloak (claim-ul student_id).
    public IdentityRecord? FindByMatricol(string matricol) =>
        accounts.FirstOrDefault(a => a.IdentifierIn(Contexts.Secretariat) == matricol);

    private static IdentityRecord Account(string username, string name, string? matricol)
    {
        var record = new IdentityRecord(Contexts.Cursuri);
        record.Identifiers.Add(new Identifier(Contexts.Cursuri, username));
        if (matricol is not null)
            record.Identifiers.Add(new Identifier(Contexts.Secretariat, matricol));
        record.Attributes.Add(new IdentityAttribute("nume", name, Contexts.Cursuri));
        return record;
    }
}
