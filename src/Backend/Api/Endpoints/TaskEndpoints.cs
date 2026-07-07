using System.Security.Claims;
using FableTodo.Application.Audit;
using FableTodo.Application.Tasks;
using FluentValidation;

namespace FableTodo.Api.Endpoints;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{workspaceId:guid}/tasks")
            .WithTags("Tasks")
            .RequireAuthorization();

        group.MapGet("/", async (
            Guid workspaceId,
            ClaimsPrincipal user,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetAllAsync(workspaceId, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        group.MapGet("/{id:guid}", async (
            Guid workspaceId,
            Guid id,
            ClaimsPrincipal user,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetByIdAsync(workspaceId, id, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        group.MapPost("/", async (
            Guid workspaceId,
            CreateTaskRequest request,
            ClaimsPrincipal user,
            IValidator<CreateTaskRequest> validator,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await service.CreateAsync(workspaceId, user.GetUserId(), request, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/workspaces/{workspaceId}/tasks/{result.Value.Id}", result.Value)
                : result.Error!.ToProblem();
        });

        group.MapPut("/{id:guid}", async (
            Guid workspaceId,
            Guid id,
            UpdateTaskRequest request,
            ClaimsPrincipal user,
            IValidator<UpdateTaskRequest> validator,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await service.UpdateAsync(workspaceId, id, user.GetUserId(), request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        group.MapDelete("/{id:guid}", async (
            Guid workspaceId,
            Guid id,
            ClaimsPrincipal user,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.DeleteAsync(workspaceId, id, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();
        });

        group.MapPost("/{id:guid}/status", async (
            Guid workspaceId,
            Guid id,
            ChangeTaskStatusRequest request,
            ClaimsPrincipal user,
            IValidator<ChangeTaskStatusRequest> validator,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await service.ChangeStatusAsync(
                workspaceId, id, user.GetUserId(), request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        group.MapPost("/{id:guid}/undo", async (
            Guid workspaceId,
            Guid id,
            ClaimsPrincipal user,
            TaskUndoService undoService,
            CancellationToken cancellationToken) =>
        {
            var result = await undoService.UndoLastAsync(workspaceId, id, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        group.MapGet("/{id:guid}/history", async (
            Guid workspaceId,
            Guid id,
            ClaimsPrincipal user,
            TaskHistoryService historyService,
            CancellationToken cancellationToken) =>
        {
            var result = await historyService.GetForTaskAsync(
                workspaceId, id, user.GetUserId(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
        });

        return app;
    }
}
