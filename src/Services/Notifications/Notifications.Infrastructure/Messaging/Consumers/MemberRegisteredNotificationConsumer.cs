using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Notifications.Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumes <see cref="MemberRegisteredV1"/> events published by the Members service.
/// </summary>
public sealed class MemberRegisteredNotificationConsumer : IConsumer<MemberRegisteredV1>
{
    private readonly ILogger<MemberRegisteredNotificationConsumer> _logger;

    public MemberRegisteredNotificationConsumer(ILogger<MemberRegisteredNotificationConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MemberRegisteredV1> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Notifications received MemberRegisteredV1 (EventId: {EventId}): Member {MemberId} ({MemberCode}, {FullName}, {Email}, {PhoneNumber}) registered in Gym {GymId}",
            message.EventId,
            message.MemberId,
            message.MemberCode,
            message.FullName,
            message.Email,
            message.PhoneNumber,
            message.GymId);

        return Task.CompletedTask;
    }
}
