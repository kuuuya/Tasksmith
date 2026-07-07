using System.Security.Claims;
using FableTodo.Application.Notifications;

namespace FableTodo.Api.Endpoints;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications")
            .WithTags("Notifications")
            .RequireAuthorization();

        group.MapGet("/", async (
            ClaimsPrincipal user,
            NotificationService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.GetMineAsync(user.GetUserId(), cancellationToken)));

        group.MapPost("/{id:guid}/read", async (
            Guid id,
            ClaimsPrincipal user,
            NotificationService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.MarkAsReadAsync(id, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();
        });

        return app;
    }
}
