using System;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class Notification : AuditableEntity
{
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string Channel { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; } = NotificationStatus.Pending;
    public DateTime? SentAt { get; private set; }

    public User? User { get; private set; }

    public void MarkSent(DateTime sentAt)
    {
        Status = NotificationStatus.Sent;
        SentAt = sentAt;
        Touch(sentAt);
    }

    public void MarkRead()
    {
        Status = NotificationStatus.Read;
        Touch();
    }

    public void MarkFailed(string reason)
    {
        Status = NotificationStatus.Failed;
        Message = $"{Message}\nErro: {reason}";
        Touch();
    }
}
