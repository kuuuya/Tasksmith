using FableTodo.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FableTodo.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<TaskItem> Tasks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
