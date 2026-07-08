using System.Security.Claims;
using Tasksmith.Application.Activities;

namespace Tasksmith.Api.Endpoints;

public static class ActivityEndpoints
{
    public static IEndpointRouteBuilder MapActivityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{workspaceId:guid}/activities")
            .WithTags("Activities")
            .RequireAuthorization();

        group.MapGet("/", async (
            Guid workspaceId,
            ClaimsPrincipal user,
            ActivityLogService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetForWorkspaceAsync(workspaceId, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        return app;
    }
}
