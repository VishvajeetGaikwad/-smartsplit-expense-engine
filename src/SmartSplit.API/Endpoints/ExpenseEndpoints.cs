using Carter;
using MediatR;
using SmartSplit.Application.DTOs;
using SmartSplit.Application.Expenses.Commands;
using SmartSplit.Application.Expenses.Queries;

namespace SmartSplit.API.Endpoints;

public class ExpenseEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var expenses = app.MapGroup("/api/expenses").WithTags("Expenses");

        expenses.MapGet("/group/{groupId:guid}", async (Guid groupId, ISender sender) =>
        {
            var result = await sender.Send(new GetExpensesByGroupQuery(groupId));
            return Results.Ok(result);
        })
        .WithName("GetExpensesByGroup")
        .Produces<IReadOnlyList<ExpenseDto>>();

        expenses.MapPost("/", async (CreateExpenseRequest request, ISender sender) =>
        {
            var result = await sender.Send(new CreateExpenseCommand(request));
            return Results.Created($"/api/expenses/{result.Id}", result);
        })
        .WithName("CreateExpense")
        .Produces<ExpenseDto>(201);

        expenses.MapDelete("/{id:guid}", async (Guid id, ISender sender) =>
        {
            await sender.Send(new DeleteExpenseCommand(id));
            return Results.NoContent();
        })
        .WithName("DeleteExpense")
        .Produces(204);
    }
}
