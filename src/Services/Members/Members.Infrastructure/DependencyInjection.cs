using GymPlatform.Messaging;
using Members.Infrastructure.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Members.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddGymMessaging(configuration, x =>
        {
            x.AddGymEntityFrameworkOutbox<MembersDbContext>();
        });

        return services;
    }
}
