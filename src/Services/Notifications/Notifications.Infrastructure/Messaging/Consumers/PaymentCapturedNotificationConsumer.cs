using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Notifications.Application.Interfaces;

namespace Notifications.Infrastructure.Messaging.Consumers;

public sealed class PaymentCapturedNotificationConsumer : IConsumer<PaymentCapturedV1>
{
    private readonly IMemberNotificationService _notificationService;
    private readonly ILogger<PaymentCapturedNotificationConsumer> _logger;

    public PaymentCapturedNotificationConsumer(
        IMemberNotificationService notificationService,
        ILogger<PaymentCapturedNotificationConsumer> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentCapturedV1> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Notifications received PaymentCapturedV1 (EventId: {EventId}) for Invoice {InvoiceNumber}, RazorpayPaymentId {RazorpayPaymentId}.",
            message.EventId, message.InvoiceNumber, message.RazorpayPaymentId);

        await _notificationService.NotifyMemberPaymentCapturedAsync(message, context.CancellationToken);
    }
}
