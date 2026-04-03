using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AssistenteInstagram.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        services.AddScoped<IActionRequestService, ActionRequestService>();
        services.AddScoped<IPublishedPostService, PublishedPostService>();
        services.AddScoped<IInstagramChatService, InstagramChatService>();
        services.AddScoped<IBackgroundMaintenanceService, BackgroundMaintenanceService>();
        return services;
    }
}
