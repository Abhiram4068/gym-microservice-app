using System;

namespace Identity.Application.DTOs.Response;

public record GymContactDto(
    Guid GymId,
    string GymName,
    string GymEmail,
    string OwnerName,
    string OwnerEmail);
