using FableTodo.Application.Abstractions;
using FableTodo.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace FableTodo.Application.Notifications;

public sealed record NotificationResponse(
    Guid Id,
    Guid WorkspaceId,
    Guid TaskId,
    string Message,
    bool IsRead,
    DateTimeOffset CreatedAt);

public sealed class NotificationService(IAppDbContext dbContext)
{
    private const int MaxEntries = 50;

    public async Task<IReadOnlyList<NotificationResponse>> GetMineAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        return await dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(MaxEntries)
            .Select(n => new NotificationResponse(
                n.Id, n.WorkspaceId, n.TaskId, n.Message, n.IsRead, n.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<Result> MarkAsReadAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        // 他人の通知は存在有無を漏らさず NotFound として扱う
        var notification = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.RecipientUserId == userId, cancellationToken);
        if (notification is null)
        {
            return Result.Failure(Error.NotFound($"Notification '{id}' was not found."));
        }

        notification.MarkAsRead();
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
