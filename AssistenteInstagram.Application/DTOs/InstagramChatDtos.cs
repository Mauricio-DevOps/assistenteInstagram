using System;
using System.Collections.Generic;

namespace AssistenteInstagram.Application.DTOs;

public sealed class InstagramChatDashboard
{
    public Guid? SelectedConversationId { get; init; }
    public IReadOnlyCollection<InstagramChatThreadSummary> Conversations { get; init; } = Array.Empty<InstagramChatThreadSummary>();
    public InstagramChatConversationDetail? SelectedConversation { get; init; }
    public int UnreadCount { get; init; }
    public DateTime GeneratedAtLocal { get; init; }
}

public sealed class InstagramChatThreadSummary
{
    public Guid ConversationId { get; init; }
    public string ExternalUserId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string? LastMessagePreview { get; init; }
    public DateTime LastMessageAtLocal { get; init; }
    public int UnreadCount { get; init; }
    public bool IsArchived { get; init; }
}

public sealed class InstagramChatConversationDetail
{
    public Guid ConversationId { get; init; }
    public string ExternalUserId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public IReadOnlyCollection<InstagramChatMessageDto> Messages { get; init; } = Array.Empty<InstagramChatMessageDto>();
}

public sealed class InstagramChatMessageDto
{
    public Guid MessageId { get; init; }
    public string Direction { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public DateTime SentAtLocal { get; init; }
    public bool IsRead { get; init; }
}
