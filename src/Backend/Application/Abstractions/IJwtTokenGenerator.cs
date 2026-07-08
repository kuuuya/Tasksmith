using Tasksmith.Domain.Users;

namespace Tasksmith.Application.Abstractions;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}
