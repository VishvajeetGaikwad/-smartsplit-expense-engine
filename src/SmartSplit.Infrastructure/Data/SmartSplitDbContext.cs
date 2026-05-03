using Microsoft.EntityFrameworkCore;
using SmartSplit.Domain.Entities;

namespace SmartSplit.Infrastructure.Data;

public class SmartSplitDbContext : DbContext
{
    public SmartSplitDbContext(DbContextOptions<SmartSplitDbContext> options) : base(options) { }

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseSplit> ExpenseSplits => Set<ExpenseSplit>();
    public DbSet<Settlement> Settlements => Set<Settlement>();
    public DbSet<ExpenseEvent> ExpenseEvents => Set<ExpenseEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Group
        modelBuilder.Entity<Group>(b =>
        {
            b.HasKey(g => g.Id);
            b.Property(g => g.Name).IsRequired().HasMaxLength(100);
            b.HasMany(g => g.Members).WithOne(m => m.Group).HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(g => g.Expenses).WithOne(e => e.Group).HasForeignKey(e => e.GroupId).OnDelete(DeleteBehavior.Cascade);
        });

        // GroupMember
        modelBuilder.Entity<GroupMember>(b =>
        {
            b.HasKey(m => m.Id);
            b.Property(m => m.Name).IsRequired().HasMaxLength(100);
            b.Property(m => m.Email).IsRequired().HasMaxLength(200);
        });

        // Expense
        modelBuilder.Entity<Expense>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.Description).IsRequired().HasMaxLength(200);
            b.Property(e => e.Amount).HasPrecision(18, 2);
            b.HasOne(e => e.PaidBy).WithMany().HasForeignKey(e => e.PaidByMemberId).OnDelete(DeleteBehavior.NoAction);
            b.HasMany(e => e.Splits).WithOne(s => s.Expense).HasForeignKey(s => s.ExpenseId).OnDelete(DeleteBehavior.Cascade);
        });

        // ExpenseSplit
        modelBuilder.Entity<ExpenseSplit>(b =>
        {
            b.HasKey(s => s.Id);
            b.Property(s => s.OwedAmount).HasPrecision(18, 2);
            b.HasOne(s => s.Member).WithMany().HasForeignKey(s => s.MemberId).OnDelete(DeleteBehavior.NoAction);
        });

        // Settlement
        modelBuilder.Entity<Settlement>(b =>
        {
            b.HasKey(s => s.Id);
            b.Property(s => s.Amount).HasPrecision(18, 2);
            b.HasOne(s => s.FromMember).WithMany().HasForeignKey(s => s.FromMemberId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne(s => s.ToMember).WithMany().HasForeignKey(s => s.ToMemberId).OnDelete(DeleteBehavior.NoAction);
        });

        // ExpenseEvent (Event Sourcing)
        modelBuilder.Entity<ExpenseEvent>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.EventType).IsRequired().HasMaxLength(50);
            b.Property(e => e.Description).IsRequired().HasMaxLength(500);
        });

        // Seed data
        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        var groupId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var member1Id = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");
        var member2Id = Guid.Parse("aaaa2222-2222-2222-2222-222222222222");
        var member3Id = Guid.Parse("aaaa3333-3333-3333-3333-333333333333");
        var member4Id = Guid.Parse("aaaa4444-4444-4444-4444-444444444444");

        modelBuilder.Entity<Group>().HasData(new Group
        {
            Id = groupId,
            Name = "Goa Trip 2024",
            Description = "Annual friends trip to Goa",
            CreatedBy = "Rahul",
            CreatedAt = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        modelBuilder.Entity<GroupMember>().HasData(
            new GroupMember { Id = member1Id, GroupId = groupId, Name = "Rahul", Email = "rahul@email.com", CreatedAt = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc) },
            new GroupMember { Id = member2Id, GroupId = groupId, Name = "Priya", Email = "priya@email.com", CreatedAt = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc) },
            new GroupMember { Id = member3Id, GroupId = groupId, Name = "Amit", Email = "amit@email.com", CreatedAt = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc) },
            new GroupMember { Id = member4Id, GroupId = groupId, Name = "Neha", Email = "neha@email.com", CreatedAt = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc) }
        );

        // Seed expenses to demonstrate the algorithm
        var expense1Id = Guid.Parse("eeee1111-1111-1111-1111-111111111111");
        var expense2Id = Guid.Parse("eeee2222-2222-2222-2222-222222222222");
        var expense3Id = Guid.Parse("eeee3333-3333-3333-3333-333333333333");

        modelBuilder.Entity<Expense>().HasData(
            new Expense { Id = expense1Id, GroupId = groupId, Description = "Hotel booking", Amount = 8000, PaidByMemberId = member1Id, ExpenseDate = new DateTime(2024, 12, 15, 0, 0, 0, DateTimeKind.Utc), CreatedAt = new DateTime(2024, 12, 15, 0, 0, 0, DateTimeKind.Utc) },
            new Expense { Id = expense2Id, GroupId = groupId, Description = "Dinner at beach shack", Amount = 3200, PaidByMemberId = member2Id, ExpenseDate = new DateTime(2024, 12, 16, 0, 0, 0, DateTimeKind.Utc), CreatedAt = new DateTime(2024, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
            new Expense { Id = expense3Id, GroupId = groupId, Description = "Scuba diving", Amount = 6000, PaidByMemberId = member3Id, ExpenseDate = new DateTime(2024, 12, 17, 0, 0, 0, DateTimeKind.Utc), CreatedAt = new DateTime(2024, 12, 17, 0, 0, 0, DateTimeKind.Utc) }
        );

        // Equal splits for all 3 expenses (4 members each)
        modelBuilder.Entity<ExpenseSplit>().HasData(
            // Hotel: 8000 / 4 = 2000 each
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0001-0001-0001-000000000001"), ExpenseId = expense1Id, MemberId = member1Id, OwedAmount = 2000, CreatedAt = new DateTime(2024, 12, 15, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0001-0002-0001-000000000001"), ExpenseId = expense1Id, MemberId = member2Id, OwedAmount = 2000, CreatedAt = new DateTime(2024, 12, 15, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0001-0003-0001-000000000001"), ExpenseId = expense1Id, MemberId = member3Id, OwedAmount = 2000, CreatedAt = new DateTime(2024, 12, 15, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0001-0004-0001-000000000001"), ExpenseId = expense1Id, MemberId = member4Id, OwedAmount = 2000, CreatedAt = new DateTime(2024, 12, 15, 0, 0, 0, DateTimeKind.Utc) },
            // Dinner: 3200 / 4 = 800 each
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0002-0001-0001-000000000001"), ExpenseId = expense2Id, MemberId = member1Id, OwedAmount = 800, CreatedAt = new DateTime(2024, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0002-0002-0001-000000000001"), ExpenseId = expense2Id, MemberId = member2Id, OwedAmount = 800, CreatedAt = new DateTime(2024, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0002-0003-0001-000000000001"), ExpenseId = expense2Id, MemberId = member3Id, OwedAmount = 800, CreatedAt = new DateTime(2024, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0002-0004-0001-000000000001"), ExpenseId = expense2Id, MemberId = member4Id, OwedAmount = 800, CreatedAt = new DateTime(2024, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
            // Scuba: 6000 / 4 = 1500 each
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0003-0001-0001-000000000001"), ExpenseId = expense3Id, MemberId = member1Id, OwedAmount = 1500, CreatedAt = new DateTime(2024, 12, 17, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0003-0002-0001-000000000001"), ExpenseId = expense3Id, MemberId = member2Id, OwedAmount = 1500, CreatedAt = new DateTime(2024, 12, 17, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0003-0003-0001-000000000001"), ExpenseId = expense3Id, MemberId = member3Id, OwedAmount = 1500, CreatedAt = new DateTime(2024, 12, 17, 0, 0, 0, DateTimeKind.Utc) },
            new ExpenseSplit { Id = Guid.Parse("5555aaaa-0003-0004-0001-000000000001"), ExpenseId = expense3Id, MemberId = member4Id, OwedAmount = 1500, CreatedAt = new DateTime(2024, 12, 17, 0, 0, 0, DateTimeKind.Utc) }
        );
    }
}
