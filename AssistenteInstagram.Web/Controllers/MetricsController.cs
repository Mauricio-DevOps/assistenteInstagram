using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.DTOs;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssistenteInstagram.Web.Controllers;

[Authorize]
public class MetricsController : Controller
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private readonly IPublishedPostService _publishedPostService;
    private readonly IPublishedPostMetricsSyncService _publishedPostMetricsSyncService;

    public MetricsController(
        IPublishedPostService publishedPostService,
        IPublishedPostMetricsSyncService publishedPostMetricsSyncService)
    {
        _publishedPostService = publishedPostService;
        _publishedPostMetricsSyncService = publishedPostMetricsSyncService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dashboard = await _publishedPostService.GetDashboardAsync(50, cancellationToken);

        var viewModel = new MetricsDashboardViewModel
        {
            GeneratedAtLocal = DateTime.Now,
            Summary = new MetricsSummaryViewModel
            {
                TotalPosts = FormatCount(dashboard.TotalPosts),
                TotalViews = FormatCount(dashboard.TotalViews),
                TotalReach = FormatCount(dashboard.TotalReach),
                EngagementRate = FormatPercent(dashboard.EngagementRate),
                TotalSaves = FormatCount(dashboard.TotalSaves),
                TotalShares = FormatCount(dashboard.TotalShares),
                TotalFollows = FormatCount(dashboard.TotalFollows),
                TotalProfileVisits = FormatCount(dashboard.TotalProfileVisits),
                PendingMetricsSyncCount = FormatCount(dashboard.PendingMetricsSyncCount)
            },
            Posts = dashboard.Posts.Select(post => new PublishedPostViewModel
            {
                Id = post.Id,
                Caption = post.Caption,
                CaptionPreview = Truncate(post.Caption, 120),
                MediaTypeLabel = TranslateMediaType(post.MediaType),
                PublishedAtLocal = post.PublishedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                SyncStatus = post.LastMetricsSyncAtUtc.HasValue
                    ? $"Sincronizado em {post.LastMetricsSyncAtUtc.Value.ToLocalTime():dd/MM/yyyy HH:mm}"
                    : "Aguardando sincronização",
                ExternalMediaId = post.ExternalMediaId,
                Permalink = post.Permalink,
                EngagementRate = FormatPercent(post.EngagementRate),
                SaveRate = FormatPercent(post.SaveRate),
                ShareRate = FormatPercent(post.ShareRate),
                FollowRate = FormatPercent(post.FollowRate),
                ProfileVisitRate = FormatPercent(post.ProfileVisitRate),
                Metrics = post.Metrics.Select(metric => new PublishedPostMetricViewModel
                {
                    Key = metric.Key,
                    Label = metric.Label,
                    ValueText = FormatMetric(metric),
                    IsDerived = metric.IsDerived
                }).ToArray()
            }).ToArray(),
            RecommendedMetrics = InstagramMetricCatalog.GetRecommendedMetrics(),
            AllMetrics = InstagramMetricCatalog.GetAllMetrics()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var result = await _publishedPostMetricsSyncService.RefreshAsync(cancellationToken);
        TempData["MetricsAlert"] = result.Message ?? (result.Success ? "Métricas atualizadas." : "Não foi possível atualizar as métricas.");
        TempData["MetricsAlertType"] = result.Success ? "success" : "danger";
        return RedirectToAction(nameof(Index));
    }

    private static string TranslateMediaType(string mediaType) => mediaType switch
    {
        "Image" => "Imagem",
        "Video" => "Vídeo",
        "Reel" => "Reel",
        "Carousel" => "Carrossel",
        "Story" => "Story",
        _ => "Desconhecido"
    };

    private static string FormatCount(decimal value)
    {
        return decimal.Truncate(value) == value
            ? value.ToString("N0", PtBr)
            : value.ToString("N1", PtBr);
    }

    private static string FormatPercent(decimal ratio)
    {
        return (ratio * 100m).ToString("N1", PtBr) + "%";
    }

    private static string FormatMetric(PublishedPostMetricValue metric)
    {
        return string.Equals(metric.Unit, "%", StringComparison.Ordinal)
            ? FormatPercent(metric.Value)
            : FormatCount(metric.Value);
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..(maxLength - 1)] + "…";
    }
}
