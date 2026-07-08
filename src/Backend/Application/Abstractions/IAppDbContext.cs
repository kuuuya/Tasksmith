using Tasksmith.Domain.Activities;
using Tasksmith.Domain.Audit;
using Tasksmith.Domain.Notifications;
using Tasksmith.Domain.Tasks;
using Tasksmith.Domain.Users;
using Tasksmith.Domain.Workspaces;
using Microsoft.EntityFrameworkCore;

namespace Tasksmith.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<TaskItem> Tasks { get; }
    DbSet<User> Users { get; }
    DbSet<Workspace> Workspaces { get; }
    DbSet<WorkspaceMember> WorkspaceMembers { get; }
    DbSet<ActivityLog> ActivityLogs { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<TaskAuditEvent> TaskAuditEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
