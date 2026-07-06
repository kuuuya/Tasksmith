using FableTodo.Application.Tasks;
using FluentValidation;

namespace FableTodo.Api.Endpoints;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks").WithTags("Tasks");

        group.MapGet("/", async (TaskService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.GetAllAsync(cancellationToken)));

        group.MapGet("/{id:guid}", async (Guid id, TaskService service, CancellationToken cancellationToken) =>
        {
            var result = await service.GetByIdAsync(id, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound();
        });

        group.MapPost("/", async (
            CreateTaskRequest request,
            IValidator<CreateTaskRequest> validator,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var response = await service.CreateAsync(request, cancellationToken);
            return Results.Created($"/api/tasks/{response.Id}", response);
        });

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateTaskRequest request,
            IValidator<UpdateTaskRequest> validator,
            TaskService service,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await service.UpdateAsync(id, request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound();
        });

        group.MapDelete("/{id:guid}", async (Guid id, TaskService service, CancellationToken cancellationToken) =>
        {
            var result = await service.DeleteAsync(id, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : Results.NotFound();
        });

        group.MapPost("/{id:guid}/complete", async (Guid id, TaskService service, CancellationToken cancellationToken) =>
        {
            var result = await service.CompleteAsync(id, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound();
        });

        group.MapPost("/{id:guid}/reopen", async (Guid id, TaskService service, CancellationToken cancellationToken) =>
        {
            var result = await service.ReopenAsync(id, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound();
        });

        return app;
    }
}
