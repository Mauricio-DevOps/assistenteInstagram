using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Application.Services;

public sealed class PublishedPostService : IPublishedPostService
{
    private readonly IPublishedPostRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public PublishedPostService(IPublishedPostRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> RegisterPublishedAsync(PublishedPostInput input, CancellationToken cancellationToken)
    {
        if (input.ActionRequestId == Guid.Empty)
        {
            return Result.Fail("SolicitaÃ§Ã£o de origem invÃ¡lida.");
        }

        if (input.InstagramAccountId == Guid.Empty)
        {
            return Result.Fail("Conta do Instagram invÃ¡lida.");
        }

        try
        {
            var existing = await _repository.GetByActionRequestIdAsync(input.ActionRequestId, cancellationToken);
            if (existing is null)
            {
                var publishedPost = PublishedPost.Register(
                    input.ActionRequestId,
                    input.InstagramAccountId,
                    input.Caption,
                    input.MediaUrl,
                    input.ExternalMediaId,
                    input.Permalink,
                    input.MediaType,
                    input.PublishedAtUtc);

                await _repository.AddAsync(publishedPost, cancellationToken);
            }
            else
            {
                existing.UpdatePublication(
                    input.Caption,
                    input.MediaUrl,
                    input.ExternalMediaId,
                    input.Permalink,
                    input.MediaType,
                    input.PublishedAtUtc);
                _repository.Update(existing);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("PublicaÃ§Ã£o registrada para acompanhamento de mÃ©tricas.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Result.Fail(ex.Message);
        }
    }

    public async Task<PublishedPostDashboard> GetDashboardAsync(int take, CancellationToken cancellationToken)
    {
        var recent = await _repository.GetRecentAsync(take, cancellationToken);
        var posts = recent
            .OrderByDescending(x => x.PublishedAtUtc)
            .Select(BuildSummary)
            .ToList();

        var allMetrics = posts.SelectMany(x => x.Metrics).ToList();
        var totalReach = posts.Sum(x => x.Metrics.Where(m => string.Equals(m.Key, "reach", StringComparison.OrdinalIgnoreCase)).Sum(m => m.Value));
        var totalViews = posts.Sum(x => PrimaryViews(x.Metrics));
        var totalEngagements = posts.Sum(x => EngagementCount(x.Metrics));
        var totalSaves = posts.Sum(x => MetricSum(x.Metrics, "saved", "saves"));
        var totalShares = posts.Sum(x => MetricSum(x.Metrics, "shares"));
        var totalFollows = posts.Sum(x => MetricSum(x.Metrics, "follows"));
        var totalProfileVisits = posts.Sum(x => MetricSum(x.Metrics, "profile_visits"));

        return new PublishedPostDashboard
        {
            TotalPosts = posts.Count,
            TotalViews = totalViews,
            TotalReach = totalReach,
            TotalEngagements = totalEngagements,
            EngagementRate = totalReach > 0 ? totalEngagements / totalReach : 0m,
            TotalSaves = totalSaves,
            TotalShares = totalShares,
            TotalFollows = totalFollows,
            TotalProfileVisits = totalProfileVisits,
            PendingMetricsSyncCount = recent.Count(x => !x.HasMetrics),
            Posts = posts
        };
    }

    public async Task<bool> HasPublishedPostAsync(Guid actionRequestId, CancellationToken cancellationToken)
    {
        var published = await _repository.GetByActionRequestIdAsync(actionRequestId, cancellationToken);
        return published is not null;
    }

    private static PublishedPostSummary BuildSummary(PublishedPost post)
    {
        var metrics = new List<PublishedPostMetricValue>();
        foreach (var metric in post.Metrics.OrderBy(x => x.MetricKey))
        {
            metrics.Add(new PublishedPostMetricValue
            {
                Key = metric.MetricKey,
                Label = metric.MetricLabel,
                Value = metric.MetricValue,
                Unit = metric.Unit,
                IsDerived = false
            });
        }

        var reach = MetricSum(metrics, "reach");
        var engagement = EngagementCount(metrics);
        var saves = MetricSum(metrics, "saved", "saves");
        var shares = MetricSum(metrics, "shares");
        var follows = MetricSum(metrics, "follows");
        var profileVisits = MetricSum(metrics, "profile_visits");

        metrics.AddRange(new[]
        {
            new PublishedPostMetricValue { Key = "engagement_rate", Label = "Taxa de engajamento", Value = reach > 0 ? engagement / reach : 0m, Unit = "%", IsDerived = true },
            new PublishedPostMetricValue { Key = "save_rate", Label = "Taxa de salvamento", Value = reach > 0 ? saves / reach : 0m, Unit = "%", IsDerived = true },
            new PublishedPostMetricValue { Key = "share_rate", Label = "Taxa de compartilhamento", Value = reach > 0 ? shares / reach : 0m, Unit = "%", IsDerived = true },
            new PublishedPostMetricValue { Key = "follow_rate", Label = "Taxa de novos seguidores", Value = reach > 0 ? follows / reach : 0m, Unit = "%", IsDerived = true },
            new PublishedPostMetricValue { Key = "profile_visit_rate", Label = "Taxa de visitas ao perfil", Value = reach > 0 ? profileVisits / reach : 0m, Unit = "%", IsDerived = true }
        });

        return new PublishedPostSummary
        {
            Id = post.Id,
            ActionRequestId = post.ActionRequestId,
            InstagramAccountId = post.InstagramAccountId,
            Caption = post.Caption,
            MediaType = post.MediaType.ToString(),
            ExternalMediaId = post.ExternalMediaId,
            Permalink = post.Permalink,
            PublishedAtUtc = post.PublishedAtUtc,
            LastMetricsSyncAtUtc = post.LastMetricsSyncAtUtc,
            Metrics = metrics,
            EngagementRate = reach > 0 ? engagement / reach : 0m,
            SaveRate = reach > 0 ? saves / reach : 0m,
            ShareRate = reach > 0 ? shares / reach : 0m,
            FollowRate = reach > 0 ? follows / reach : 0m,
            ProfileVisitRate = reach > 0 ? profileVisits / reach : 0m
        };
    }

    private static decimal MetricSum(IEnumerable<PublishedPostMetricValue> metrics, params string[] keys)
    {
        return metrics
            .Where(metric => keys.Any(key => string.Equals(metric.Key, key, StringComparison.OrdinalIgnoreCase)))
            .Sum(metric => metric.Value);
    }

    private static decimal PrimaryViews(IEnumerable<PublishedPostMetricValue> metrics)
    {
        var views = MetricSum(metrics, "views", "content_views", "plays", "impressions");
        return views;
    }

    private static decimal EngagementCount(IEnumerable<PublishedPostMetricValue> metrics)
    {
        var totalInteractions = MetricSum(metrics, "total_interactions");
        if (totalInteractions > 0)
        {
            return totalInteractions;
        }

        return MetricSum(metrics, "likes", "comments", "shares", "saved", "saves", "replies", "reposts", "quotes", "thread_shares", "thread_replies");
    }
}
