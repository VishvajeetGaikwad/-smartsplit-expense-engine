using MediatR;
using SmartSplit.Application.DTOs;
using SmartSplit.Domain.Abstractions;

namespace SmartSplit.Application.Groups.Queries;

// ═══════════════════════════════════════════
// Get All Groups
// ═══════════════════════════════════════════
public record GetGroupsQuery() : IRequest<IReadOnlyList<GroupDto>>;

public class GetGroupsHandler(IGroupRepository repo) : IRequestHandler<GetGroupsQuery, IReadOnlyList<GroupDto>>
{
    public async Task<IReadOnlyList<GroupDto>> Handle(GetGroupsQuery query, CancellationToken ct)
    {
        var groups = await repo.GetAllAsync(ct);
        return groups.Select(g => new GroupDto(
            g.Id,
            g.Name,
            g.Description,
            g.CreatedBy,
            g.CreatedAt,
            g.Members.Select(m => new GroupMemberDto(m.Id, m.Name, m.Email)).ToList()
        )).ToList();
    }
}

// ═══════════════════════════════════════════
// Get Group by ID (with members)
// ═══════════════════════════════════════════
public record GetGroupByIdQuery(Guid GroupId) : IRequest<GroupDto?>;

public class GetGroupByIdHandler(IGroupRepository repo) : IRequestHandler<GetGroupByIdQuery, GroupDto?>
{
    public async Task<GroupDto?> Handle(GetGroupByIdQuery query, CancellationToken ct)
    {
        var group = await repo.GetByIdWithMembersAsync(query.GroupId, ct);
        if (group is null) return null;

        return new GroupDto(
            group.Id,
            group.Name,
            group.Description,
            group.CreatedBy,
            group.CreatedAt,
            group.Members.Select(m => new GroupMemberDto(m.Id, m.Name, m.Email)).ToList());
    }
}
