using Billing.Application.Interfaces.Repositories;
using Billing.Infrastructure.Persistence;
using Billing.Infrastructure.Persistence.Repositories;
using GymPlatform.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Billing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection must be configured via dotnet user-secrets or environment variables.");
        }

        services.AddDbContext<BillingDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(BillingDbContext).Assembly.FullName);
                    sqlOptions.MigrationsHistoryTable("__BillingMigrationsHistory");
                }));

        services.AddScoped<IMembershipPlanRepository, MembershipPlanRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddGymMessaging(configuration, x =>
        {
            x.AddGymEntityFrameworkOutbox<BillingDbContext>();
        });

        return services;
    }
}
