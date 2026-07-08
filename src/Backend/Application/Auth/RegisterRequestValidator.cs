using Tasksmith.Domain.Users;
using FluentValidation;

namespace Tasksmith.Application.Auth;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public const int PasswordMinLength = 8;

    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(User.EmailMaxLength);

        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .MaximumLength(User.DisplayNameMaxLength);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(PasswordMinLength);
    }
}
