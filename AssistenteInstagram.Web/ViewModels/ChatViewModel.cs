using System;
using System.Collections.Generic;

namespace AssistenteInstagram.Web.ViewModels;

public sealed class ChatViewModel
{
    public Guid? SelectedConversationId { get; init; }
    public int UnreadCount { get; init; }
    public DateTime GeneratedAtLocal { get; init; }
    public IReadOnlyCollection<ChatConversationSummaryViewModel> Conversations { get; init; } = Array.Empty<ChatConversationSummaryViewModel>();
    public ChatConversationDetailViewModel? SelectedConversation { get; init; }
    public string? AlertMessage { get; init; }
    public string AlertType { get; init; } = "info";
}

public sealed class ChatConversationSummaryViewModel
{
    public Guid ConversationId { get; init; }
    public string ExternalUserId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string? LastMessagePreview { get; init; }
    public string LastMessageAtLocal { get; init; } = string.Empty;
    public int UnreadCount { get; init; }
    public bool IsArchived { get; init; }
}

public sealed class ChatConversationDetailViewModel
{
    public Guid ConversationId { get; init; }
    public string ExternalUserId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public IReadOnlyCollection<ChatMessageViewModel> Messages { get; init; } = Array.Empty<ChatMessageViewModel>();
}

public sealed class ChatMessageViewModel
{
    public Guid MessageId { get; init; }
    public string Direction { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string SentAtLocal { get; init; } = string.Empty;
    public bool IsRead { get; init; }
    public bool IsOutbound { get; init; }
}
