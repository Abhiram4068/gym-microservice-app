using System;

namespace Notifications.Application.DTOs;

public record GymContactDto(
    Guid GymId,
    string GymName,
    string GymEmail,
    string OwnerName,
    string OwnerEmail);
