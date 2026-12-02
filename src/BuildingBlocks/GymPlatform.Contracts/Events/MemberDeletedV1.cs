using System;

namespace GymPlatform.Contracts.Events;

/// <summary>
/// Published when a member profile is soft-deleted in the Members service.
/// </summary>
public sealed record MemberDeletedV1(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    Guid GymId,
    Guid MemberId,
    string Email);
