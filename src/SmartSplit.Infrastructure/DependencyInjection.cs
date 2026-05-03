using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartSplit.Domain.Abstractions;
using SmartSplit.Infrastructure.Data;
using SmartSplit.Infrastructure.Repositories;

namespace SmartSplit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddDbContext<SmartSplitDbContext>(options =>
            options.UseInMemoryDatabase("SmartSplitDb"));

        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<ISettlementRepository, SettlementRepository>();
        services.AddScoped<IExpenseEventRepository, ExpenseEventRepository>();

        return services;
    }
}
