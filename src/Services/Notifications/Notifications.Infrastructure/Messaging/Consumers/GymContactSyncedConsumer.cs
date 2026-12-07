using System;
using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Notifications.Application.Interfaces;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Messaging.Consumers;

public class GymContactSyncedConsumer : IConsumer<GymContactSyncedV1>
{
    private readonly IGymContactRepository _gymContactRepository;
    private readonly ILogger<GymContactSyncedConsumer> _logger;

    public GymContactSyncedConsumer(
        IGymContactRepository gymContactRepository,
        ILogger<GymContactSyncedConsumer> logger)
    {
        _gymContactRepository = gymContactRepository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<GymContactSyncedV1> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Syncing local GymContact read model for Gym {GymId} ({GymName}), OwnerEmail {OwnerEmail}.",
            message.GymId, message.GymName, message.OwnerEmail);

        var updatedAtUtc = message.OccurredAtUtc == default
            ? DateTime.UtcNow
            : message.OccurredAtUtc.UtcDateTime;

        await _gymContactRepository.UpsertAsync(
            new GymContact
            {
                GymId = message.GymId,
                GymName = message.GymName,
                GymEmail = message.GymEmail,
                OwnerName = message.OwnerName,
                OwnerEmail = message.OwnerEmail,
                UpdatedAtUtc = updatedAtUtc
            },
            context.CancellationToken);
    }
}
