using System.Threading.Tasks;
using Billing.Application.Interfaces.Repositories;
using GymPlatform.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Billing.Infrastructure.Messaging.Consumers;

public sealed class MemberDeletedBillingConsumer : IConsumer<MemberDeletedV1>
{
    private readonly IBillingMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<MemberDeletedBillingConsumer> _logger;

    public MemberDeletedBillingConsumer(
        IBillingMemberRepository memberRepository,
        IUnitOfWork unitOfWork,
        ILogger<MemberDeletedBillingConsumer> logger)
    {
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<MemberDeletedV1> context)
    {
        var message = context.Message;

        await _memberRepository.MarkDeletedAsync(
            message.MemberId,
            message.GymId,
            message.OccurredAtUtc,
            context.CancellationToken);

        await _unitOfWork.SaveChangesAsync(context.CancellationToken);

        _logger.LogInformation(
            "Marked BillingMember {MemberId} deleted in Gym {GymId} (EventId: {EventId}).",
            message.MemberId, message.GymId, message.EventId);
    }
}
