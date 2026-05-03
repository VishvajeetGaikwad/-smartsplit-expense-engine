using Carter;
using MediatR;
using SmartSplit.Application.DTOs;
using SmartSplit.Application.Settlements.Commands;
using SmartSplit.Application.Settlements.Queries;

namespace SmartSplit.API.Endpoints;

public class SettlementEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var settlements = app.MapGroup("/api/settlements").WithTags("Settlements");

        // Get group summary with balances + AI-optimized settlement suggestions
        settlements.MapGet("/summary/{groupId:guid}", async (Guid groupId, ISender sender) =>
        {
            var result = await sender.Send(new GetGroupSummaryQuery(groupId));
            return Results.Ok(result);
        })
        .WithName("GetGroupSummary")
        .Produces<GroupSummaryDto>();

        // Settle a debt between two members
        settlements.MapPost("/settle", async (SettleDebtRequest request, ISender sender) =>
        {
            var result = await sender.Send(new SettleDebtCommand(request));
            return Results.Created($"/api/settlements/{result.Id}", result);
        })
        .WithName("SettleDebt")
        .Produces<SettlementDto>(201);

        // Get activity log (event sourcing)
        settlements.MapGet("/activity/{groupId:guid}", async (Guid groupId, ISender sender) =>
        {
            var result = await sender.Send(new GetGroupActivityQuery(groupId));
            return Results.Ok(result);
        })
        .WithName("GetGroupActivity")
        .Produces<IReadOnlyList<ExpenseEventDto>>();
    }
}
