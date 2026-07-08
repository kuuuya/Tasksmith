using Tasksmith.Application.Abstractions;
using Tasksmith.Application.Common;
using Tasksmith.Domain.Users;
using Tasksmith.Domain.Workspaces;
using Microsoft.EntityFrameworkCore;

namespace Tasksmith.Application.Auth;

public sealed class AuthService(
    IAppDbContext dbContext,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator tokenGenerator,
    TimeProvider timeProvider)
{
    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);

        var emailTaken = await dbContext.Users.AnyAsync(u => u.Email == email, cancellationToken);
        if (emailTaken)
        {
            return Result.Failure<AuthResponse>(Error.Conflict("This email address is already registered."));
        }

        var now = timeProvider.GetUtcNow();
        var user = User.Create(email, request.DisplayName, passwordHasher.Hash(request.Password), now);
        dbContext.Users.Add(user);

        // 空状態を避けるため個人ワークスペースを自動作成する (ADR 0004)
        var personalWorkspace = Workspace.Create($"{user.DisplayName} のワークスペース", user.Id, now);
        dbContext.Workspaces.Add(personalWorkspace);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(ToAuthResponse(user));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        // 不正な形式でも例外にせず「認証失敗」として扱うため、ここでは単純な正規化に留める
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            // ユーザーの存在有無を漏らさないため同じメッセージを返す
            return Result.Failure<AuthResponse>(Error.Unauthorized("Invalid email or password."));
        }

        return Result.Success(ToAuthResponse(user));
    }

    private AuthResponse ToAuthResponse(User user)
        => new(tokenGenerator.GenerateToken(user), user.Id, user.Email, user.DisplayName);
}
