using System;
using System.Collections.Generic;
using System.Linq;

namespace AssistenteInstagram.Web.ViewModels;

public sealed class MetricsDashboardViewModel
{
    public DateTime GeneratedAtLocal { get; init; }
    public MetricsSummaryViewModel Summary { get; init; } = new();
    public IReadOnlyCollection<PublishedPostViewModel> Posts { get; init; } = Array.Empty<PublishedPostViewModel>();
    public IReadOnlyCollection<MetricDefinitionViewModel> RecommendedMetrics { get; init; } = Array.Empty<MetricDefinitionViewModel>();
    public IReadOnlyCollection<MetricDefinitionViewModel> AllMetrics { get; init; } = Array.Empty<MetricDefinitionViewModel>();
}

public sealed class MetricsSummaryViewModel
{
    public string TotalPosts { get; init; } = "0";
    public string TotalViews { get; init; } = "0";
    public string TotalReach { get; init; } = "0";
    public string EngagementRate { get; init; } = "0%";
    public string TotalSaves { get; init; } = "0";
    public string TotalShares { get; init; } = "0";
    public string TotalFollows { get; init; } = "0";
    public string TotalProfileVisits { get; init; } = "0";
    public string PendingMetricsSyncCount { get; init; } = "0";
}

public sealed class PublishedPostViewModel
{
    public Guid Id { get; init; }
    public string Caption { get; init; } = string.Empty;
    public string CaptionPreview { get; init; } = string.Empty;
    public string MediaTypeLabel { get; init; } = string.Empty;
    public string PublishedAtLocal { get; init; } = string.Empty;
    public string SyncStatus { get; init; } = string.Empty;
    public string? ExternalMediaId { get; init; }
    public string? Permalink { get; init; }
    public string EngagementRate { get; init; } = "0%";
    public string SaveRate { get; init; } = "0%";
    public string ShareRate { get; init; } = "0%";
    public string FollowRate { get; init; } = "0%";
    public string ProfileVisitRate { get; init; } = "0%";
    public IReadOnlyCollection<PublishedPostMetricViewModel> Metrics { get; init; } = Array.Empty<PublishedPostMetricViewModel>();
}

public sealed class PublishedPostMetricViewModel
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string ValueText { get; init; } = string.Empty;
    public bool IsDerived { get; init; }
}

public sealed class MetricDefinitionViewModel
{
    public string Category { get; init; } = string.Empty;
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string AppliesTo { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string WhyItMatters { get; init; } = string.Empty;
    public bool IsRecommended { get; init; }
}

public static class InstagramMetricCatalog
{
    public static IReadOnlyCollection<MetricDefinitionViewModel> GetAllMetrics()
    {
        return new[]
        {
            Metric("Exposição", "views", "Views", "Posts, Reels e vídeos", "Quantidade total de visualizações do conteúdo.", "É o melhor indicador de alcance bruto quando você quer saber quantas vezes o conteúdo foi consumido.", true),
            Metric("Exposição", "reach", "Reach", "Posts, Reels e vídeos", "Número de contas únicas alcançadas.", "Ajuda a medir distribuição real e comparar o tamanho da audiência atingida.", true),
            Metric("Exposição", "impressions", "Impressions", "Todos os formatos suportados", "Quantidade de exibições do conteúdo.", "Útil para entender repetição de exposição e eficiência do algoritmo.", true),
            Metric("Exposição", "content_views", "Content views", "Conteúdos com vídeo", "Número de visualizações do conteúdo.", "Bom para comparar atenção em posts com vídeo e Reels.", true),
            Metric("Engajamento", "engagement", "Engagement", "Posts e mídia profissional", "Interações agregadas do conteúdo.", "Mostra se o público não só viu, mas também reagiu ao post.", true),
            Metric("Engajamento", "total_interactions", "Total interactions", "Posts e mídia profissional", "Soma das interações associadas ao post.", "É o KPI mais direto para saber se o conteúdo gerou reação.", true),
            Metric("Engajamento", "likes", "Likes", "Posts, Reels e vídeos", "Quantidade de curtidas.", "Serve como sinal rápido de aceitação, mas não deve ser o único KPI.", true),
            Metric("Engajamento", "comments", "Comments", "Posts, Reels e vídeos", "Quantidade de comentários.", "Ajuda a medir profundidade da resposta do público e potencial de comunidade.", true),
            Metric("Engajamento", "shares", "Shares", "Posts, Reels e vídeos", "Quantidade de compartilhamentos.", "É um dos melhores sinais de viralidade e distribuição orgânica.", true),
            Metric("Engajamento", "saved", "Saved", "Posts, Reels e vídeos", "Quantidade de salvamentos.", "Indica conteúdo de valor recorrente, tutorial, referência ou consulta futura.", true),
            Metric("Engajamento", "replies", "Replies", "Stories e conteúdos suportados", "Quantidade de respostas diretas.", "Mostra interesse mais ativo e ajuda a validar CTA ou conteúdo conversacional.", false),
            Metric("Engajamento", "reposts", "Reposts", "Conteúdos suportados", "Quantidade de republicações.", "Boa métrica de amplificação e prova social.", false),
            Metric("Engajamento", "quotes", "Quotes", "Conteúdos suportados", "Quantidade de reposts com comentário.", "Indica engajamento com interpretação própria do público.", false),
            Metric("Vídeo", "plays", "Plays", "Vídeos e Reels", "Quantidade de reproduções.", "Ajuda a entender apelo inicial e o volume total de consumo.", true),
            Metric("Vídeo", "ig_reels_video_view_total_time", "Reels total watch time", "Reels", "Tempo total assistido.", "Bom para medir retenção e interesse real no conteúdo em vídeo.", true),
            Metric("Vídeo", "ig_reels_avg_watch_time", "Reels avg watch time", "Reels", "Tempo médio assistido.", "Excelente para comparar a força do gancho e da retenção.", true),
            Metric("Vídeo", "clips_replays_count", "Replays", "Reels e clipes", "Quantidade de replay.", "Sinal de alto interesse quando o público assiste novamente.", true),
            Metric("Vídeo", "ig_reels_aggregated_all_plays_count", "Aggregated all plays", "Reels", "Soma agregada de reproduções.", "Útil para entender o volume total de consumo do Reel.", false),
            Metric("Vídeo", "reels_skip_rate", "Skip rate", "Reels", "Taxa de pulo do conteúdo.", "Ajuda a avaliar se o gancho falha nos primeiros segundos.", true),
            Metric("Conversão", "profile_visits", "Profile visits", "Posts e Reels", "Visitas ao perfil originadas pelo conteúdo.", "Mostra intenção de aprofundamento no seu perfil e funil de descoberta.", true),
            Metric("Conversão", "profile_activity", "Profile activity", "Posts e Reels", "Ações no perfil após a visualização.", "Ajuda a medir intenção de ação, não apenas consumo.", false),
            Metric("Conversão", "follows", "Follows", "Posts e Reels", "Novos seguidores atribuídos ao conteúdo.", "É a conversão mais clara para crescimento de audiência.", true),
            Metric("Distribuição", "navigation", "Navigation", "Stories e alguns formatos", "Uso dos controles de navegação.", "Ajuda a entender se o público avança ou abandona a sequência.", false),
            Metric("Crosspost", "thread_replies", "Thread replies", "Threads", "Respostas em posts crosspostados.", "Útil apenas se houver publicação cruzada para Threads.", false),
            Metric("Crosspost", "thread_shares", "Thread shares", "Threads", "Compartilhamentos em Threads.", "Mostra distribuição em canais conectados.", false),
            Metric("Crosspost", "threads_views", "Threads views", "Threads", "Visualizações em Threads.", "Ajuda quando o conteúdo é reutilizado em Threads.", false),
            Metric("Crosspost", "threads_media_clicks", "Threads media clicks", "Threads", "Cliques na mídia do Threads.", "Mostra interesse adicional em conteúdo crosspostado.", false),
            Metric("Crosspost", "threads_reposts", "Threads reposts", "Threads", "Republicações em Threads.", "Ajuda a medir amplificação fora do Instagram.", false),
            Metric("Crosspost", "facebook_views", "Facebook views", "Crosspost no Facebook", "Visualizações no Facebook.", "Útil se houver distribuição cruzada pela Meta.", false),
            Metric("Crosspost", "crossposted_views", "Crossposted views", "Crossposts", "Visualizações agregadas em crossposts.", "Ajuda a acompanhar o alcance fora do Instagram.", false)
        };
    }

    public static IReadOnlyCollection<MetricDefinitionViewModel> GetRecommendedMetrics()
    {
        return GetAllMetrics().Where(metric => metric.IsRecommended).ToArray();
    }

    private static MetricDefinitionViewModel Metric(
        string category,
        string key,
        string label,
        string appliesTo,
        string description,
        string whyItMatters,
        bool isRecommended)
    {
        return new MetricDefinitionViewModel
        {
            Category = category,
            Key = key,
            Label = label,
            AppliesTo = appliesTo,
            Description = description,
            WhyItMatters = whyItMatters,
            IsRecommended = isRecommended
        };
    }
}
