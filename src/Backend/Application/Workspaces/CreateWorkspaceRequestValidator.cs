using Tasksmith.Domain.Workspaces;
using FluentValidation;

namespace Tasksmith.Application.Workspaces;

public sealed class CreateWorkspaceRequestValidator : AbstractValidator<CreateWorkspaceRequest>
{
    public CreateWorkspaceRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(Workspace.NameMaxLength);
    }
}
