using Tasksmith.Domain.Users;
using FluentAssertions;

namespace Tasksmith.UnitTests.Domain;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 7, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_有効な入力_メールが正規化されて設定される()
    {
        var user = User.Create("  Kuya@Example.COM ", "クーヤ", "hash", Now);

        user.Email.Should().Be("kuya@example.com");
        user.DisplayName.Should().Be("クーヤ");
        user.PasswordHash.Should().Be("hash");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void NormalizeEmail_不正な形式_例外が発生する(string email)
    {
        var act = () => User.NormalizeEmail(email);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_表示名が空白_例外が発生する()
    {
        var act = () => User.Create("kuya@example.com", "  ", "hash", Now);

        act.Should().Throw<ArgumentException>();
    }
}
