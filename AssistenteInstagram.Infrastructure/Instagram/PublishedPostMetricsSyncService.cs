using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Domain.Enums;
using AssistenteInstagram.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Infrastructure.Instagram;

public sealed class PublishedPostMetricsSyncService : IPublishedPostMetricsSyncService
{
    private readonly HttpClient _httpClient;
    private readonly InstagramOptions _options;
    private readonly IPublishedPostRepository _publishedPostRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PublishedPostMetricsSyncService> _logger;

    public PublishedPostMetricsSyncService(
        HttpClient httpClient,
        IOptions<InstagramOptions> options,
        IPublishedPostRepository publishedPostRepository,
        IUnitOfWork unitOfWork,
        ILogger<PublishedPostMetricsSyncService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _publishedPostRepository = publishedPostRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> RefreshAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.AccessToken) || string.IsNullOrWhiteSpace(_options.BusinessAccountId))
        {
            return Result.Fail("Configuração do Instagram ausente. Não foi possível atualizar métricas.");
        }

        var posts = await _publishedPostRepository.GetAllAsync(cancellationToken);
        var permalinkLookup = await BuildPermalinkLookupAsync(cancellationToken);

        var targets = posts
            .Select(post => new SyncTarget(post, ResolveExternalMediaId(post, permalinkLookup)))
            .Where(target => !string.IsNullOrWhiteSpace(target.ExternalMediaId))
            .ToArray();

        if (targets.Length == 0)
        {
            return Result.Ok("Nenhum post publicado com identificador do Instagram para atualizar.");
        }

        var updated = 0;
        var skipped = 0;
        var failed = 0;

        foreach (var target in targets)
        {
            try
            {
                var insights = await FetchInsightsAsync(target.Post, target.ExternalMediaId!, cancellationToken);
                if (insights.Count == 0)
                {
                    skipped++;
                    continue;
                }

                target.Post.ReplaceMetrics(insights, DateTime.UtcNow);
                updated++;
            }
            catch (Exception ex)
            {
                failed++;
                _logger.LogWarning(ex, "Falha ao atualizar métricas do post {PostId}.", target.Post.Id);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok($"Atualização concluída: {updated} post(s) atualizado(s), {skipped} sem métricas novas e {failed} com falha.");
    }

    private async Task<Dictionary<string, string>> BuildPermalinkLookupAsync(CancellationToken cancellationToken)
    {
        var endpoint = $"{BaseApiUrl()}/{_options.BusinessAccountId}/media?fields=id,permalink&limit=100&access_token={_options.AccessToken}";
        var response = await _httpClient.GetAsync(endpoint, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Não foi possível carregar a lista de mídias para resolver IDs faltantes. Status: {Status}. Corpo: {Body}", response.StatusCode, payload);
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        using var document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("data", out var dataElement) || dataElement.ValueKind != JsonValueKind.Array)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in dataElement.EnumerateArray())
        {
            var id = item.TryGetProperty("id", out var idElement) ? idElement.GetString() : null;
            var permalink = item.TryGetProperty("permalink", out var permalinkElement) ? permalinkElement.GetString() : null;
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(permalink))
            {
                continue;
            }

            lookup[permalink] = id;
        }

        return lookup;
    }

    private static string? ResolveExternalMediaId(PublishedPost post, IReadOnlyDictionary<string, string> permalinkLookup)
    {
        if (!string.IsNullOrWhiteSpace(post.ExternalMediaId))
        {
            return post.ExternalMediaId;
        }

        if (string.IsNullOrWhiteSpace(post.Permalink))
        {
            return null;
        }

        return permalinkLookup.TryGetValue(post.Permalink, out var mediaId) ? mediaId : null;
    }

    private async Task<IReadOnlyCollection<PublishedPostMetric>> FetchInsightsAsync(PublishedPost post, string mediaId, CancellationToken cancellationToken)
    {
        var metrics = new List<PublishedPostMetric>();

        var commonMetrics = new[]
        {
            "reach",
            "impressions",
            "engagement",
            "likes",
            "comments",
            "shares",
            "saved",
            "total_interactions",
            "profile_visits",
            "follows"
        };

        metrics.AddRange(await FetchMetricBatchAsync(post, mediaId, commonMetrics, cancellationToken));

        if (post.MediaType is PublishedPostMediaType.Video or PublishedPostMediaType.Reel)
        {
            var videoMetrics = new[]
            {
                "plays",
                "views",
                "content_views",
                "ig_reels_video_view_total_time",
                "ig_reels_avg_watch_time",
                "clips_replays_count",
                "ig_reels_aggregated_all_plays_count",
                "reels_skip_rate"
            };

            metrics.AddRange(await FetchMetricBatchAsync(post, mediaId, videoMetrics, cancellationToken));
        }

        return metrics;
    }

    private async Task<IReadOnlyCollection<PublishedPostMetric>> FetchMetricBatchAsync(
        PublishedPost post,
        string mediaId,
        IReadOnlyList<string> metrics,
        CancellationToken cancellationToken)
    {
        if (metrics.Count == 0)
        {
            return Array.Empty<PublishedPostMetric>();
        }

        if (metrics.Count == 1)
        {
            var single = await FetchSingleMetricAsync(post, mediaId, metrics[0], cancellationToken);
            return single is null ? Array.Empty<PublishedPostMetric>() : new[] { single };
        }

        try
        {
            return await FetchMetricsAsync(post, mediaId, metrics, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Falha ao buscar lote de métricas para {PostId}. Dividindo lote.", post.Id);
        }

        var midpoint = metrics.Count / 2;
        var left = await FetchMetricBatchAsync(post, mediaId, metrics.Take(midpoint).ToArray(), cancellationToken);
        var right = await FetchMetricBatchAsync(post, mediaId, metrics.Skip(midpoint).ToArray(), cancellationToken);
        return left.Concat(right).ToArray();
    }

    private async Task<IReadOnlyCollection<PublishedPostMetric>> FetchMetricsAsync(
        PublishedPost post,
        string mediaId,
        IReadOnlyList<string> metrics,
        CancellationToken cancellationToken)
    {
        var metricParam = string.Join(",", metrics);
        var endpoint = $"{BaseApiUrl()}/{mediaId}/insights?metric={Uri.EscapeDataString(metricParam)}&access_token={_options.AccessToken}";
        var response = await _httpClient.GetAsync(endpoint, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogDebug("Consulta de métricas falhou para {PostId}. Status: {Status}. Corpo: {Body}", post.Id, response.StatusCode, payload);
            throw new InvalidOperationException("Falha na consulta de métricas.");
        }

        using var document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("data", out var dataElement) || dataElement.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<PublishedPostMetric>();
        }

        var collectedAtUtc = DateTime.UtcNow;
        var result = new List<PublishedPostMetric>();

        foreach (var item in dataElement.EnumerateArray())
        {
            var key = item.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            var value = ExtractMetricValue(item);
            var label = item.TryGetProperty("title", out var titleElement) ? titleElement.GetString() : null;
            var unit = ResolveUnit(key);
            result.Add(PublishedPostMetric.Create(
                post.Id,
                key,
                label ?? ResolveLabel(key),
                value,
                unit,
                "instagram_graph_api",
                collectedAtUtc));
        }

        return result;
    }

    private async Task<PublishedPostMetric?> FetchSingleMetricAsync(
        PublishedPost post,
        string mediaId,
        string metricKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var metrics = await FetchMetricsAsync(post, mediaId, new[] { metricKey }, cancellationToken);
            return metrics.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Métrica {MetricKey} não suportada para o post {PostId}.", metricKey, post.Id);
            return null;
        }
    }

    private static decimal ExtractMetricValue(JsonElement item)
    {
        if (!item.TryGetProperty("values", out var valuesElement) || valuesElement.ValueKind != JsonValueKind.Array)
        {
            return 0m;
        }

        var first = valuesElement.EnumerateArray().FirstOrDefault();
        if (first.ValueKind == JsonValueKind.Undefined)
        {
            return 0m;
        }

        if (first.TryGetProperty("value", out var valueElement))
        {
            if (valueElement.ValueKind == JsonValueKind.Number && valueElement.TryGetDecimal(out var number))
            {
                return number;
            }

            if (valueElement.ValueKind == JsonValueKind.String && decimal.TryParse(valueElement.GetString(), out var parsed))
            {
                return parsed;
            }
        }

        return 0m;
    }

    private static string ResolveLabel(string metricKey) => metricKey switch
    {
        "reach" => "Reach",
        "impressions" => "Impressions",
        "engagement" => "Engagement",
        "likes" => "Likes",
        "comments" => "Comments",
        "shares" => "Shares",
        "saved" => "Saved",
        "total_interactions" => "Total interactions",
        "profile_visits" => "Profile visits",
        "follows" => "Follows",
        "plays" => "Plays",
        "views" => "Views",
        "content_views" => "Content views",
        "ig_reels_video_view_total_time" => "Reels total watch time",
        "ig_reels_avg_watch_time" => "Reels avg watch time",
        "clips_replays_count" => "Replays",
        "ig_reels_aggregated_all_plays_count" => "Aggregated all plays",
        "reels_skip_rate" => "Skip rate",
        _ => metricKey
    };

    private static string? ResolveUnit(string metricKey) => metricKey switch
    {
        "reels_skip_rate" => "%",
        _ => null
    };

    private string BaseApiUrl() => string.IsNullOrWhiteSpace(_options.GraphApiBaseUrl)
        ? "https://graph.facebook.com/v25.0"
        : _options.GraphApiBaseUrl.TrimEnd('/');

    private sealed record SyncTarget(PublishedPost Post, string? ExternalMediaId);
}
