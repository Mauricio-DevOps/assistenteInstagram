using System;
using System.Collections.Generic;
using System.Linq;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class InstagramConversation : AuditableEntity, IAggregateRoot
{
    private readonly List<InstagramDirectMessage> _messages = new();

    private InstagramConversation()
    {
    }

    public Guid InstagramAccountId { get; private set; }
    public string ExternalUserId { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string? LastMessagePreview { get; private set; }
    public DateTime LastMessageAtUtc { get; private set; }
    public int UnreadCount { get; private set; }
    public bool IsArchived { get; private set; }

    public IReadOnlyCollection<InstagramDirectMessage> Messages => _messages.AsReadOnly();

    public static InstagramConversation Open(
        Guid instagramAccountId,
        string externalUserId,
        string displayName,
        DateTime lastMessageAtUtc)
    {
        if (instagramAccountId == Guid.Empty)
        {
            throw new ArgumentException("Conta do Instagram inválida.", nameof(instagramAccountId));
        }

        if (string.IsNullOrWhiteSpace(externalUserId))
        {
            throw new ArgumentException("Identificador externo inválido.", nameof(externalUserId));
        }

        return new InstagramConversation
        {
            InstagramAccountId = instagramAccountId,
            ExternalUserId = externalUserId.Trim(),
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? externalUserId.Trim() : displayName.Trim(),
            LastMessageAtUtc = lastMessageAtUtc,
            UnreadCount = 0,
            IsArchived = false
        };
    }

    public void Rename(string displayName)
    {
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            DisplayName = displayName.Trim();
            Touch();
        }
    }

    public InstagramDirectMessage AddMessage(
        InstagramMessageDirection direction,
        string messageId,
        string body,
        DateTime sentAtUtc,
        bool isRead,
        string? rawPayload = null)
    {
        var message = InstagramDirectMessage.Create(
            Id,
            direction,
            messageId,
            body,
            sentAtUtc,
            isRead,
            rawPayload);

        _messages.Add(message);
        LastMessagePreview = body.Length <= 120 ? body : body[..120];
        LastMessageAtUtc = sentAtUtc;
        if (direction == InstagramMessageDirection.Inbound && !isRead)
        {
            UnreadCount++;
        }

        Touch(sentAtUtc);
        return message;
    }

    public void MarkRead()
    {
        UnreadCount = 0;
        foreach (var message in _messages.Where(message => message.Direction == InstagramMessageDirection.Inbound && !message.IsRead))
        {
            message.MarkRead();
        }
        Touch();
    }

    public void Archive()
    {
        IsArchived = true;
        Touch();
    }
}
