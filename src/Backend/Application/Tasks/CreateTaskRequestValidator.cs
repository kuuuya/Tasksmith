using FableTodo.Domain.Tasks;
using FluentValidation;

namespace FableTodo.Application.Tasks;

public sealed class CreateTaskRequestValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(TaskItem.TitleMaxLength);

        RuleFor(x => x.Description)
            .MaximumLength(TaskItem.DescriptionMaxLength);

        RuleFor(x => x.Recurrence).IsInEnum();

        RuleFor(x => x.DueDate)
            .NotNull()
            .When(x => x.Recurrence != RecurrenceType.None)
            .WithMessage("Recurring tasks require a due date.");
    }
}
