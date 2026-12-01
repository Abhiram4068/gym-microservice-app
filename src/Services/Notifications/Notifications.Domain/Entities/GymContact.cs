using System;

namespace Notifications.Domain.Entities;

public class GymContact
{
    public Guid GymId { get; set; }
    public string GymName { get; set; } = string.Empty;
    public string GymEmail { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
