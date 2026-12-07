using GymPlatform.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Notifications.Application.Interfaces;
using Notifications.Application.Services;
using Notifications.Infrastructure.Email;
using Notifications.Infrastructure.Messaging;
using Notifications.Infrastructure.Messaging.Consumers;
using Notifications.Infrastructure.Persistence;
using Notifications.Infrastructure.Persistence.Repositories;
using Notifications.Infrastructure.Sms;

namespace Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        services.AddDbContext<NotificationsDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sql => sql.MigrationsHistoryTable("__NotificationsMigrationsHistory")));

        services.Configure<EmailSettings>(settings =>
            configuration.GetSection(EmailSettings.SectionName).Bind(settings));

        services.Configure<TwilioSettings>(settings =>
        {
            var twilioSection = configuration.GetSection(TwilioSettings.SectionName);
            if (twilioSection.Exists())
            {
                twilioSection.Bind(settings);
            }
            else
            {
                configuration.GetSection("TwilioSettings").Bind(settings);
            }
        });

        services.AddScoped<IGymContactRepository, GymContactRepository>();
        services.AddScoped<IInAppNotificationRepository, InAppNotificationRepository>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<ISmsSender, TwilioSmsSender>();
        services.TryAddScoped<IRealtimeNotificationPublisher, NullRealtimeNotificationPublisher>();
        services.AddScoped<IInAppNotificationService, InAppNotificationService>();
        services.AddScoped<IMemberNotificationService, MemberNotificationService>();

        services.AddGymMessaging(configuration, x =>
        {
            x.AddConsumer<MemberRegisteredNotificationConsumer>();
            x.AddConsumer<GymContactSyncedConsumer>();
        });

        return services;
    }
}
