using System;
using System.Collections.Generic;
using System.Linq;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class PublishedPost : AuditableEntity, IAggregateRoot
{
    private readonly List<PublishedPostMetric> _metrics = new();

    private PublishedPost()
    {
    }

    public Guid ActionRequestId { get; private set; }
    public Guid InstagramAccountId { get; private set; }
    public string Caption { get; private set; } = string.Empty;
    public string? MediaUrl { get; private set; }
    public string? ExternalMediaId { get; private set; }
    public string? Permalink { get; private set; }
    public PublishedPostMediaType MediaType { get; private set; } = PublishedPostMediaType.Unknown;
    public DateTime PublishedAtUtc { get; private set; }
    public DateTime? LastMetricsSyncAtUtc { get; private set; }

    public IReadOnlyCollection<PublishedPostMetric> Metrics => _metrics.AsReadOnly();

    public static PublishedPost Register(
        Guid actionRequestId,
        Guid instagramAccountId,
        string caption,
        string? mediaUrl,
        string? externalMediaId,
        string? permalink,
        PublishedPostMediaType mediaType,
        DateTime publishedAtUtc)
    {
        if (actionRequestId == Guid.Empty)
        {
            throw new ArgumentException("Solicitação de origem inválida.", nameof(actionRequestId));
        }

        if (instagramAccountId == Guid.Empty)
        {
            throw new ArgumentException("Conta do Instagram inválida.", nameof(instagramAccountId));
        }

        return new PublishedPost
        {
            ActionRequestId = actionRequestId,
            InstagramAccountId = instagramAccountId,
            Caption = caption ?? string.Empty,
            MediaUrl = string.IsNullOrWhiteSpace(mediaUrl) ? null : mediaUrl.Trim(),
            ExternalMediaId = string.IsNullOrWhiteSpace(externalMediaId) ? null : externalMediaId.Trim(),
            Permalink = string.IsNullOrWhiteSpace(permalink) ? null : permalink.Trim(),
            MediaType = mediaType,
            PublishedAtUtc = publishedAtUtc
        };
    }

    public void UpdatePublication(
        string caption,
        string? mediaUrl,
        string? externalMediaId,
        string? permalink,
        PublishedPostMediaType mediaType,
        DateTime publishedAtUtc)
    {
        Caption = caption ?? string.Empty;
        MediaUrl = string.IsNullOrWhiteSpace(mediaUrl) ? null : mediaUrl.Trim();
        ExternalMediaId = string.IsNullOrWhiteSpace(externalMediaId) ? null : externalMediaId.Trim();
        Permalink = string.IsNullOrWhiteSpace(permalink) ? null : permalink.Trim();
        MediaType = mediaType;
        PublishedAtUtc = publishedAtUtc;
        Touch(publishedAtUtc);
    }

    public void ReplaceMetrics(IEnumerable<PublishedPostMetric> metrics, DateTime collectedAtUtc)
    {
        _metrics.Clear();
        _metrics.AddRange(metrics);
        LastMetricsSyncAtUtc = collectedAtUtc;
        Touch(collectedAtUtc);
    }

    public void AddMetric(PublishedPostMetric metric, DateTime collectedAtUtc)
    {
        if (metric.PublishedPostId != Id && metric.PublishedPostId != Guid.Empty)
        {
            throw new InvalidOperationException("Métrica não pertence ao post informado.");
        }

        _metrics.Add(metric);
        LastMetricsSyncAtUtc = collectedAtUtc;
        Touch(collectedAtUtc);
    }

    public decimal GetMetricValue(params string[] keys)
    {
        foreach (var key in keys.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            var match = _metrics.LastOrDefault(x => string.Equals(x.MetricKey, key, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match.MetricValue;
            }
        }

        return 0m;
    }

    public bool HasMetrics => _metrics.Count > 0;
}
