using System;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class InstagramDirectMessage : AuditableEntity
{
    private InstagramDirectMessage()
    {
    }

    public Guid InstagramConversationId { get; private set; }
    public InstagramMessageDirection Direction { get; private set; }
    public string ExternalMessageId { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public DateTime SentAtUtc { get; private set; }
    public bool IsRead { get; private set; }
    public string? RawPayload { get; private set; }

    public InstagramConversation? Conversation { get; private set; }

    public static InstagramDirectMessage Create(
        Guid conversationId,
        InstagramMessageDirection direction,
        string externalMessageId,
        string body,
        DateTime sentAtUtc,
        bool isRead,
        string? rawPayload)
    {
        if (conversationId == Guid.Empty)
        {
            throw new ArgumentException("Conversa inválida.", nameof(conversationId));
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Mensagem vazia.", nameof(body));
        }

        return new InstagramDirectMessage
        {
            InstagramConversationId = conversationId,
            Direction = direction,
            ExternalMessageId = string.IsNullOrWhiteSpace(externalMessageId) ? Guid.NewGuid().ToString("N") : externalMessageId.Trim(),
            Body = body.Trim(),
            SentAtUtc = sentAtUtc,
            IsRead = isRead,
            RawPayload = string.IsNullOrWhiteSpace(rawPayload) ? null : rawPayload
        };
    }

    public void MarkRead()
    {
        IsRead = true;
        Touch();
    }
}
