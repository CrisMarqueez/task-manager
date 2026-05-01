using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.UseCases.Tasks;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromServices] ITaskRepository tasks,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var result = await ListTasks.Handle(new ListTasks.Request(userId), tasks, cancellationToken);
        return Ok(result.Select(ToDto));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(
        [FromRoute] Guid id,
        [FromServices] ITaskRepository tasks,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        try
        {
            var task = await GetTask.Handle(new GetTask.Request(userId, id), tasks, cancellationToken);
            if (task is null) return NotFound();
            return Ok(ToDto(task));
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] UpsertTaskRequest request,
        [FromServices] ITaskRepository tasks,
        [FromServices] TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var result = await CreateTask.Handle(
            new CreateTask.Request(userId, request.Title, request.Description, request.Status, request.DueDate),
            tasks,
            timeProvider,
            cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = result.TaskId }, new { id = result.TaskId });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpsertTaskRequest request,
        [FromServices] ITaskRepository tasks,
        [FromServices] TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        try
        {
            await UpdateTask.Handle(
                new UpdateTask.Request(userId, id, request.Title, request.Description, request.Status, request.DueDate),
                tasks,
                timeProvider,
                cancellationToken);

            return NoContent();
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound();
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        [FromServices] ITaskRepository tasks,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        try
        {
            await DeleteTask.Handle(new DeleteTask.Request(userId, id), tasks, cancellationToken);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound();
        }
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(sub, out var id) ? id : throw new UnauthorizedAccessException("Invalid token.");
    }

    private static TaskDto ToDto(TaskItem task)
    {
        return new TaskDto(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDate,
            task.CreatedAt,
            task.UpdatedAt);
    }

    public sealed record UpsertTaskRequest(string Title, string Description, TaskItemStatus Status, DateOnly? DueDate);

    public sealed record TaskDto(
        Guid Id,
        string Title,
        string Description,
        TaskItemStatus Status,
        DateOnly? DueDate,
        DateTimeOffset CreatedAt,
        DateTimeOffset? UpdatedAt);
}

