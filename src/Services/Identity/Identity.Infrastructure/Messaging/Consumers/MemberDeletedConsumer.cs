using System;
using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using Identity.Application.Interfaces.Repositories;
using Identity.Domain.Enums;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumes <see cref="MemberDeletedV1"/> events published by the Members service
/// and marks the corresponding Identity user account as Deleted.
/// </summary>
public sealed class MemberDeletedConsumer : IConsumer<MemberDeletedV1>
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<MemberDeletedConsumer> _logger;

    public MemberDeletedConsumer(
        IUserRepository userRepository,
        ILogger<MemberDeletedConsumer> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<MemberDeletedV1> context)
    {
        var message = context.Message;
        var cancellationToken = context.CancellationToken;

        var user = await _userRepository.GetByMemberIdAsync(message.MemberId, cancellationToken);

        if (user is null && !string.IsNullOrWhiteSpace(message.Email))
        {
            var normalizedEmail = message.Email.Trim().ToLowerInvariant();
            var candidate = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
            if (candidate is not null && candidate.GymId == message.GymId && candidate.Role == UserRole.Member)
            {
                user = candidate;
            }
        }

        if (user is null)
        {
            _logger.LogWarning(
                "Skipping MemberDeletedV1 (EventId: {EventId}): No Identity user found for Member {MemberId} in Gym {GymId}.",
                message.EventId,
                message.MemberId,
                message.GymId);
            return;
        }

        if (user.Status == UserStatus.Deleted)
        {
            _logger.LogInformation(
                "Skipping MemberDeletedV1 (EventId: {EventId}): Identity user {UserId} is already Deleted.",
                message.EventId,
                user.Id);
            return;
        }

        user.Status = UserStatus.Deleted;
        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.UpdateAsync(user, cancellationToken);

        _logger.LogInformation(
            "Identity user {UserId} for Member {MemberId} marked as Deleted (EventId: {EventId}).",
            user.Id,
            message.MemberId,
            message.EventId);
    }
}
