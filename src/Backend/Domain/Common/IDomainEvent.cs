namespace FableTodo.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
