using FableTodo.Domain.Tasks;
using FableTodo.Domain.Users;
using FableTodo.Domain.Workspaces;
using Microsoft.EntityFrameworkCore;

namespace FableTodo.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<TaskItem> Tasks { get; }
    DbSet<User> Users { get; }
    DbSet<Workspace> Workspaces { get; }
    DbSet<WorkspaceMember> WorkspaceMembers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
