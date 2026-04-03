using System;
using AssistenteInstagram.Domain.Abstractions;

namespace AssistenteInstagram.Domain.Entities;

public class PublishedPostMetric : AuditableEntity
{
    private PublishedPostMetric()
    {
    }

    public Guid PublishedPostId { get; private set; }
    public string MetricKey { get; private set; } = string.Empty;
    public string MetricLabel { get; private set; } = string.Empty;
    public decimal MetricValue { get; private set; }
    public string? Unit { get; private set; }
    public string? Source { get; private set; }
    public DateTime CollectedAtUtc { get; private set; }

    public PublishedPost? PublishedPost { get; private set; }

    public static PublishedPostMetric Create(
        Guid publishedPostId,
        string metricKey,
        string metricLabel,
        decimal metricValue,
        string? unit,
        string? source,
        DateTime collectedAtUtc)
    {
        if (publishedPostId == Guid.Empty)
        {
            throw new ArgumentException("Post publicado inválido.", nameof(publishedPostId));
        }

        if (string.IsNullOrWhiteSpace(metricKey))
        {
            throw new ArgumentException("Chave da métrica obrigatória.", nameof(metricKey));
        }

        if (string.IsNullOrWhiteSpace(metricLabel))
        {
            throw new ArgumentException("Nome da métrica obrigatório.", nameof(metricLabel));
        }

        return new PublishedPostMetric
        {
            PublishedPostId = publishedPostId,
            MetricKey = metricKey.Trim(),
            MetricLabel = metricLabel.Trim(),
            MetricValue = metricValue,
            Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim(),
            Source = string.IsNullOrWhiteSpace(source) ? null : source.Trim(),
            CollectedAtUtc = collectedAtUtc
        };
    }
}
