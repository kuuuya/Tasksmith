using FableTodo.Domain.Users;

namespace FableTodo.Application.Abstractions;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}
