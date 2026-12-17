using TixHub.Domain.Accounts;

namespace TixHub.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}
