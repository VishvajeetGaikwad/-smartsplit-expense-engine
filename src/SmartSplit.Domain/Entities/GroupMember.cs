using SmartSplit.Domain.Common;

namespace SmartSplit.Domain.Entities;

public class GroupMember : Entity
{
    public Guid GroupId { get; set; }
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;

    // Navigation
    public Group Group { get; set; } = default!;
}
