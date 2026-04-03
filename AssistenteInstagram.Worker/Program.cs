using AssistenteInstagram.Application.DependencyInjection;
using AssistenteInstagram.Infrastructure.DependencyInjection;
using AssistenteInstagram.Infrastructure.Options;
using AssistenteInstagram.Persistence.DependencyInjection;
using AssistenteInstagram.Worker;
using AssistenteInstagram.Worker.Jobs;
using AssistenteInstagram.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddApplicationLayer()
    .AddPersistence(builder.Configuration)
    .AddInfrastructure();

builder.Services.Configure<MediaAnalysisOptions>(builder.Configuration.GetSection("MediaAnalysis"));

builder.Services.AddSingleton<JobScheduler>();
builder.Services.AddSingleton<BackgroundJobBase, PendingExpirationJob>();
builder.Services.AddSingleton<BackgroundJobBase, TokenRefreshJob>();
builder.Services.AddSingleton<BackgroundJobBase, ScheduledActionJob>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
