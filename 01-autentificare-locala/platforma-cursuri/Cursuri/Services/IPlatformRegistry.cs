using Cursuri.Models;

namespace Cursuri.Services;

public interface IPlatformRegistry
{
    IReadOnlyList<IdentityRecord> GetAll();
    IdentityRecord? FindByUsername(string username);
    IdentityRecord? FindByMatricol(string matricol);
}
