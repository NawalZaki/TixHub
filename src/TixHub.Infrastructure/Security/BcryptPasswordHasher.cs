using TixHub.Application.Common.Interfaces;

namespace TixHub.Infrastructure.Security;

/// <summary>
/// NFR-9: Passwords are never stored in readable form.
/// Uses BCrypt with work factor 12.
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash);
}
