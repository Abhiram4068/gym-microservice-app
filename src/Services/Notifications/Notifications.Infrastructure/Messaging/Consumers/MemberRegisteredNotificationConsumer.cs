using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Notifications.Application.Interfaces;

namespace Notifications.Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumes <see cref="MemberRegisteredV1"/> events published by the Members service.
/// </summary>
public sealed class MemberRegisteredNotificationConsumer : IConsumer<MemberRegisteredV1>
{
    private readonly IMemberNotificationService _notificationService;
    private readonly ILogger<MemberRegisteredNotificationConsumer> _logger;

    public MemberRegisteredNotificationConsumer(
        IMemberNotificationService notificationService,
        ILogger<MemberRegisteredNotificationConsumer> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<MemberRegisteredV1> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Notifications received MemberRegisteredV1 (EventId: {EventId}): Member {MemberId} ({MemberCode}, {FullName}) registered in Gym {GymId}",
            message.EventId,
            message.MemberId,
            message.MemberCode,
            message.FullName,
            message.GymId);

        await _notificationService.NotifyOwnerOnMemberRegisteredAsync(message, context.CancellationToken);
        await _notificationService.NotifyMemberOnRegisteredAsync(message, context.CancellationToken);
    }
}
