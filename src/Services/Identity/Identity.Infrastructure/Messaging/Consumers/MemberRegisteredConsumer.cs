using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using Identity.Application.Interfaces.Repositories;
using Identity.Application.Interfaces.Services;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumes <see cref="MemberRegisteredV1"/> events published by the Members service
/// and provisions an Identity login account linked to the registered member.
/// </summary>
public sealed class MemberRegisteredConsumer : IConsumer<MemberRegisteredV1>
{
    private const string PasswordAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%";

    private readonly IUserRepository _userRepository;
    private readonly IGymRepository _gymRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MemberRegisteredConsumer> _logger;

    public MemberRegisteredConsumer(
        IUserRepository userRepository,
        IGymRepository gymRepository,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        ILogger<MemberRegisteredConsumer> logger)
    {
        _userRepository = userRepository;
        _gymRepository = gymRepository;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<MemberRegisteredV1> context)
    {
        var message = context.Message;
        var cancellationToken = context.CancellationToken;

        if (await _gymRepository.GetByIdAsync(message.GymId, cancellationToken) is null)
        {
            _logger.LogWarning(
                "Skipping MemberRegisteredV1 (EventId: {EventId}): Gym {GymId} does not exist in Identity.",
                message.EventId,
                message.GymId);
            return;
        }

        if (await _userRepository.ExistsByMemberIdAsync(message.MemberId, cancellationToken))
        {
            _logger.LogInformation(
                "Skipping MemberRegisteredV1 (EventId: {EventId}): User already exists for Member {MemberId}.",
                message.EventId,
                message.MemberId);
            return;
        }

        var normalizedEmail = message.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            _logger.LogWarning(
                "Skipping MemberRegisteredV1 (EventId: {EventId}): Email {Email} is already in use in Identity.",
                message.EventId,
                normalizedEmail);
            return;
        }

        var (firstName, lastName) = SplitFullName(message.FullName);
        var temporaryPassword = ResolveTemporaryPassword();

        var user = new User
        {
            Id = Guid.NewGuid(),
            GymId = message.GymId,
            MemberId = message.MemberId,
            FirstName = firstName,
            LastName = lastName,
            Email = normalizedEmail,
            PhoneNumber = string.IsNullOrWhiteSpace(message.PhoneNumber) ? null : message.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.HashPassword(temporaryPassword),
            Role = UserRole.Member,
            Status = UserStatus.Active,
            MustChangePassword = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user, cancellationToken);

        _logger.LogInformation(
            "Provisioned Member User {UserId} for Member {MemberId} ({MemberCode}) in Gym {GymId} (EventId: {EventId}).",
            user.Id,
            message.MemberId,
            message.MemberCode,
            message.GymId,
            message.EventId);
    }

    private string ResolveTemporaryPassword()
    {
        var configuredPassword = _configuration["MemberProvisioning:DefaultPassword"];
        if (!string.IsNullOrWhiteSpace(configuredPassword))
        {
            return configuredPassword;
        }

        return RandomNumberGenerator.GetString(PasswordAlphabet, 16);
    }

    private static (string FirstName, string LastName) SplitFullName(string fullName)
    {
        var trimmed = (fullName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return ("Member", string.Empty);
        }

        var spaceIndex = trimmed.IndexOf(' ');
        if (spaceIndex < 0)
        {
            return (trimmed, string.Empty);
        }

        var firstName = trimmed[..spaceIndex].Trim();
        var lastName = trimmed[(spaceIndex + 1)..].Trim();
        return (firstName, lastName);
    }
}
