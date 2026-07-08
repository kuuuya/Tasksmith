using System.Security.Claims;
using Tasksmith.Application.Workspaces;
using FluentValidation;

namespace Tasksmith.Api.Endpoints;

public static class WorkspaceEndpoints
{
    public static IEndpointRouteBuilder MapWorkspaceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces").WithTags("Workspaces").RequireAuthorization();

        group.MapGet("/", async (ClaimsPrincipal user, WorkspaceService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.GetMineAsync(user.GetUserId(), cancellationToken)));

        group.MapPost("/", async (
            CreateWorkspaceRequest request,
            ClaimsPrincipal user,
            IValidator<CreateWorkspaceRequest> validator,
            WorkspaceService service,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var response = await service.CreateAsync(user.GetUserId(), request, cancellationToken);
            return Results.Created($"/api/workspaces/{response.Id}", response);
        });

        group.MapGet("/{workspaceId:guid}/members", async (
            Guid workspaceId,
            ClaimsPrincipal user,
            WorkspaceService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetMembersAsync(workspaceId, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        group.MapPost("/{workspaceId:guid}/members", async (
            Guid workspaceId,
            AddMemberRequest request,
            ClaimsPrincipal user,
            IValidator<AddMemberRequest> validator,
            WorkspaceService service,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await service.AddMemberAsync(workspaceId, user.GetUserId(), request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        group.MapDelete("/{workspaceId:guid}/members/{targetUserId:guid}", async (
            Guid workspaceId,
            Guid targetUserId,
            ClaimsPrincipal user,
            WorkspaceService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.RemoveMemberAsync(
                workspaceId, user.GetUserId(), targetUserId, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();
        });

        return app;
    }
}
