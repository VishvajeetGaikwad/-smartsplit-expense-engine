using MediatR;
using SmartSplit.Application.DTOs;
using SmartSplit.Domain.Abstractions;
using SmartSplit.Domain.Entities;

namespace SmartSplit.Application.Groups.Commands;

// ═══════════════════════════════════════════
// Create Group
// ═══════════════════════════════════════════
public record CreateGroupCommand(CreateGroupRequest Request) : IRequest<GroupDto>;

public class CreateGroupHandler(IGroupRepository repo) : IRequestHandler<CreateGroupCommand, GroupDto>
{
    public async Task<GroupDto> Handle(CreateGroupCommand cmd, CancellationToken ct)
    {
        var group = new Group
        {
            Name = cmd.Request.Name,
            Description = cmd.Request.Description,
            CreatedBy = cmd.Request.CreatedBy,
            Members = cmd.Request.Members.Select(m => new GroupMember
            {
                Name = m.Name,
                Email = m.Email
            }).ToList()
        };

        var created = await repo.CreateAsync(group, ct);

        return new GroupDto(
            created.Id,
            created.Name,
            created.Description,
            created.CreatedBy,
            created.CreatedAt,
            created.Members.Select(m => new GroupMemberDto(m.Id, m.Name, m.Email)).ToList());
    }
}

// ═══════════════════════════════════════════
// Delete Group
// ═══════════════════════════════════════════
public record DeleteGroupCommand(Guid GroupId) : IRequest<bool>;

public class DeleteGroupHandler(IGroupRepository repo) : IRequestHandler<DeleteGroupCommand, bool>
{
    public async Task<bool> Handle(DeleteGroupCommand cmd, CancellationToken ct)
    {
        await repo.DeleteAsync(cmd.GroupId, ct);
        return true;
    }
}
