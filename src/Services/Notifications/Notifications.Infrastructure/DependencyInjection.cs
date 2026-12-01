using GymPlatform.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application.Interfaces;
using Notifications.Application.Services;
using Notifications.Infrastructure.Email;
using Notifications.Infrastructure.Messaging.Consumers;

namespace Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<EmailSettings>(settings =>
            configuration.GetSection(EmailSettings.SectionName).Bind(settings));
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IMemberNotificationService, MemberNotificationService>();

        services.AddGymMessaging(configuration, x =>
        {
            x.AddConsumer<MemberRegisteredNotificationConsumer>();
        });

        return services;
    }
}
