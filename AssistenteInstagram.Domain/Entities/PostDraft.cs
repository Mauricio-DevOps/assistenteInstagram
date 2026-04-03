using System;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class PostDraft : AuditableEntity
{
    public Guid InstagramAccountId { get; private set; }
    public string Caption { get; private set; } = string.Empty;
    public string? MediaUrl { get; private set; }
    public DateTime? ScheduledAt { get; private set; }
    public PostDraftStatus Status { get; private set; } = PostDraftStatus.Draft;

    public InstagramAccount? InstagramAccount { get; private set; }

    public void Schedule(DateTime scheduledAt)
    {
        ScheduledAt = scheduledAt;
        Status = PostDraftStatus.Scheduled;
        Touch();
    }

    public void MarkPublished()
    {
        Status = PostDraftStatus.Published;
        Touch();
    }
}
