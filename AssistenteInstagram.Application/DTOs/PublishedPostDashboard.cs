using System;
using System.Collections.Generic;

namespace AssistenteInstagram.Application.DTOs;

public sealed class PublishedPostDashboard
{
    public int TotalPosts { get; init; }
    public decimal TotalViews { get; init; }
    public decimal TotalReach { get; init; }
    public decimal TotalEngagements { get; init; }
    public decimal EngagementRate { get; init; }
    public decimal TotalSaves { get; init; }
    public decimal TotalShares { get; init; }
    public decimal TotalFollows { get; init; }
    public decimal TotalProfileVisits { get; init; }
    public int PendingMetricsSyncCount { get; init; }
    public IReadOnlyCollection<PublishedPostSummary> Posts { get; init; } = Array.Empty<PublishedPostSummary>();
}

public sealed class PublishedPostSummary
{
    public Guid Id { get; init; }
    public Guid ActionRequestId { get; init; }
    public Guid InstagramAccountId { get; init; }
    public string Caption { get; init; } = string.Empty;
    public string MediaType { get; init; } = string.Empty;
    public string? ExternalMediaId { get; init; }
    public string? Permalink { get; init; }
    public DateTime PublishedAtUtc { get; init; }
    public DateTime? LastMetricsSyncAtUtc { get; init; }
    public IReadOnlyCollection<PublishedPostMetricValue> Metrics { get; init; } = Array.Empty<PublishedPostMetricValue>();
    public decimal EngagementRate { get; init; }
    public decimal SaveRate { get; init; }
    public decimal ShareRate { get; init; }
    public decimal FollowRate { get; init; }
    public decimal ProfileVisitRate { get; init; }
}

public sealed class PublishedPostMetricValue
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public decimal Value { get; init; }
    public string? Unit { get; init; }
    public bool IsDerived { get; init; }
}
