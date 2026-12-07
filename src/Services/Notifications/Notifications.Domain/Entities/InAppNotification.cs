using System;

namespace Notifications.Domain.Entities;

public class InAppNotification
{
    public Guid Id { get; set; }
    public Guid? GymId { get; set; }
    public string? TargetRole { get; set; }
    public Guid? RecipientUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? ReferenceUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
