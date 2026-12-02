using GymPlatform.Messaging;
using Identity.Infrastructure.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddGymMessaging(configuration, x =>
        {
            x.AddGymEntityFrameworkOutbox<IdentityDbContext>();
        });

        return services;
    }
}
