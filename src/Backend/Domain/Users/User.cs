namespace Tasksmith.Domain.Users;

public sealed class User
{
    public const int EmailMaxLength = 256;
    public const int DisplayNameMaxLength = 100;

    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private User()
    {
        // EF Core 用
    }

    public static User Create(string email, string displayName, string passwordHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new User
        {
            Id = Guid.NewGuid(),
            Email = NormalizeEmail(email),
            DisplayName = ValidateDisplayName(displayName),
            PasswordHash = passwordHash,
            CreatedAt = now,
        };
    }

    /// <summary>メールアドレスの比較・一意制約は正規化済みの値で行う。</summary>
    public static string NormalizeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > EmailMaxLength || !normalized.Contains('@'))
        {
            throw new ArgumentException("Invalid email address.", nameof(email));
        }

        return normalized;
    }

    private static string ValidateDisplayName(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        var trimmed = displayName.Trim();
        if (trimmed.Length > DisplayNameMaxLength)
        {
            throw new ArgumentException(
                $"Display name must be {DisplayNameMaxLength} characters or fewer.", nameof(displayName));
        }

        return trimmed;
    }
}
