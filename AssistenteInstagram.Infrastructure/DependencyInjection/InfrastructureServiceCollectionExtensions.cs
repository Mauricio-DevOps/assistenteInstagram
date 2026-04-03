using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Infrastructure.Background;
using AssistenteInstagram.Infrastructure.Instagram;
using AssistenteInstagram.Infrastructure.Media;
using AssistenteInstagram.Infrastructure.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace AssistenteInstagram.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddHttpClient<IInstagramIntegrationService, InstagramIntegrationService>();
        services.AddHttpClient<IPublishedPostMetricsSyncService, PublishedPostMetricsSyncService>();
        services.AddSingleton<IMediaStorageService, AzureBlobMediaStorageService>();
        services.AddSingleton<IMediaFileOrganizer, MediaFileOrganizer>();
        services.AddScoped<IMediaAnalysisService, FileSystemMediaAnalysisService>();
        services.AddScoped<NotificationDispatcher>();
        services.AddScoped<ActionRequestProcessor>();

        return services;
    }
}
