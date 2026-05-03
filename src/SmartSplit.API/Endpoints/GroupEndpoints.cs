using Carter;
using MediatR;
using SmartSplit.Application.DTOs;
using SmartSplit.Application.Groups.Commands;
using SmartSplit.Application.Groups.Queries;

namespace SmartSplit.API.Endpoints;

public class GroupEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/groups").WithTags("Groups");

        group.MapGet("/", async (ISender sender) =>
        {
            var groups = await sender.Send(new GetGroupsQuery());
            return Results.Ok(groups);
        })
        .WithName("GetGroups")
        .Produces<IReadOnlyList<GroupDto>>();

        group.MapGet("/{id:guid}", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetGroupByIdQuery(id));
            return result is not null ? Results.Ok(result) : Results.NotFound();
        })
        .WithName("GetGroupById")
        .Produces<GroupDto>()
        .Produces(404);

        group.MapPost("/", async (CreateGroupRequest request, ISender sender) =>
        {
            var result = await sender.Send(new CreateGroupCommand(request));
            return Results.Created($"/api/groups/{result.Id}", result);
        })
        .WithName("CreateGroup")
        .Produces<GroupDto>(201);

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender) =>
        {
            await sender.Send(new DeleteGroupCommand(id));
            return Results.NoContent();
        })
        .WithName("DeleteGroup")
        .Produces(204);
    }
}
