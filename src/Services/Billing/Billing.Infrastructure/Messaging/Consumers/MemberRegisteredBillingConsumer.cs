using System.Threading.Tasks;
using Billing.Application.Interfaces.Services;
using GymPlatform.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Billing.Infrastructure.Messaging.Consumers;

public sealed class MemberRegisteredBillingConsumer : IConsumer<MemberRegisteredV1>
{
    private readonly IBillingInvoiceService _invoiceService;
    private readonly ILogger<MemberRegisteredBillingConsumer> _logger;

    public MemberRegisteredBillingConsumer(
        IBillingInvoiceService invoiceService,
        ILogger<MemberRegisteredBillingConsumer> logger)
    {
        _invoiceService = invoiceService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<MemberRegisteredV1> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Billing processing MemberRegisteredV1 (EventId: {EventId}) for Member {MemberId} ({MemberCode}), PlanId={PlanId}.",
            message.EventId, message.MemberId, message.MemberCode, message.PlanId);

        await _invoiceService.CreateInitialInvoiceAndPaymentLinkAsync(message, context.CancellationToken);
    }
}
