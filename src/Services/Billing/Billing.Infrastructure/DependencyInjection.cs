using System;
using Billing.Application.Interfaces.External;
using Billing.Application.Interfaces.Repositories;
using Billing.Application.Options;
using Billing.Infrastructure.External;
using Billing.Infrastructure.Messaging.Consumers;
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
        IConfiguration configuration,
        bool isProduction = false)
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

        services.Configure<BillingPaymentOptions>(configuration.GetSection(BillingPaymentOptions.SectionName));
        services.Configure<RazorpaySettings>(configuration.GetSection(RazorpaySettings.SectionName));

        var paymentProvider = configuration.GetValue<string>($"{BillingPaymentOptions.SectionName}:PaymentProvider") ?? "Razorpay";
        if (string.Equals(paymentProvider, "Mock", StringComparison.OrdinalIgnoreCase))
        {
            if (isProduction)
            {
                throw new InvalidOperationException("Mock payment provider cannot be used in Production.");
            }

            services.AddScoped<IRazorpayClient, MockRazorpayClient>();
        }
        else
        {
            var baseUrl = configuration.GetValue<string>($"{RazorpaySettings.SectionName}:BaseUrl")
                          ?? "https://api.razorpay.com/v1/";

            services.AddHttpClient<IRazorpayClient, RazorpayClient>(client =>
            {
                client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });
        }

        services.AddScoped<IMembershipPlanRepository, MembershipPlanRepository>();
        services.AddScoped<IBillingMemberRepository, BillingMemberRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IWebhookReceiptRepository, WebhookReceiptRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddGymMessaging(configuration, x =>
        {
            x.AddConsumer<MemberRegisteredBillingConsumer>();
            x.AddConsumer<MemberDeletedBillingConsumer>();
            x.AddGymEntityFrameworkOutbox<BillingDbContext>();
        });

        return services;
    }
}
