using GymPlatform.Messaging;
using Members.Infrastructure.Data;
using Members.Infrastructure.Messaging.Consumers;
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
            x.AddConsumer<MembershipPlanSyncedConsumer>();
            x.AddConsumer<PaymentCapturedConsumer>();
            x.AddGymEntityFrameworkOutbox<MembersDbContext>();
        });

        return services;
    }
}
