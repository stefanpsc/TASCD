using Cursuri.Models;

namespace Cursuri.Services;

public interface IPlatformRegistry
{
    IReadOnlyList<IdentityRecord> GetAll();
    IdentityRecord? FindByUsername(string username);
    IdentityRecord? FindByMatricol(string matricol);
    bool VerifyPassword(IdentityRecord account, string password);
    bool SetRole(string username, string role);
    string? ResetPassword(string username);
    bool Delete(string username);
}
