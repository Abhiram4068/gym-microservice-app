using System;

namespace GymPlatform.Contracts.Events;

/// <summary>
/// Published when a gym's contact information is registered or approved so downstream services can maintain a local read model.
/// </summary>
public sealed record GymContactSyncedV1(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    Guid GymId,
    string GymName,
    string GymEmail,
    string OwnerName,
    string OwnerEmail);
