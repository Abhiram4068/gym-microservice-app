using GymPlatform.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Infrastructure.Messaging.Consumers;

namespace Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddGymMessaging(configuration, x =>
        {
            // Creates the queue in the CloudAMQP
            x.AddConsumer<MemberRegisteredNotificationConsumer>();
        });

        return services;
    }
}
