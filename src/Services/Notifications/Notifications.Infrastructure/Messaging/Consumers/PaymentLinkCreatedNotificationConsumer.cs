using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Notifications.Application.Interfaces;

namespace Notifications.Infrastructure.Messaging.Consumers;

public sealed class PaymentLinkCreatedNotificationConsumer : IConsumer<PaymentLinkCreatedV1>
{
    private readonly IMemberNotificationService _notificationService;
    private readonly ILogger<PaymentLinkCreatedNotificationConsumer> _logger;

    public PaymentLinkCreatedNotificationConsumer(
        IMemberNotificationService notificationService,
        ILogger<PaymentLinkCreatedNotificationConsumer> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentLinkCreatedV1> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Notifications received PaymentLinkCreatedV1 (EventId: {EventId}) for Invoice {InvoiceNumber}, Member {MemberId}.",
            message.EventId, message.InvoiceNumber, message.MemberId);

        await _notificationService.NotifyMemberPaymentLinkCreatedAsync(message, context.CancellationToken);
    }
}
