using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Persistence.Contexts;
using AssistenteInstagram.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssistenteInstagram.Persistence.DependencyInjection;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Server=localhost;Database=AssistenteInstagram;Trusted_Connection=True;TrustServerCertificate=True";

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IActionRequestRepository, ActionRequestRepository>();
        services.AddScoped<IPublishedPostRepository, PublishedPostRepository>();
        services.AddScoped<IInstagramAccountRepository, InstagramAccountRepository>();
        services.AddScoped<IInstagramChatRepository, InstagramChatRepository>();
        services.AddScoped<IUnitOfWork, EntityFrameworkUnitOfWork>();

        return services;
    }
}
