using FableTodo.Domain.Workspaces;
using FluentValidation;

namespace FableTodo.Application.Workspaces;

public sealed class CreateWorkspaceRequestValidator : AbstractValidator<CreateWorkspaceRequest>
{
    public CreateWorkspaceRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(Workspace.NameMaxLength);
    }
}
