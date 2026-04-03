using System;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Worker.Jobs;

public sealed class ScheduledActionJob : BackgroundJobBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ScheduledActionJob> _logger;

    public ScheduledActionJob(IServiceProvider serviceProvider, ILogger<ScheduledActionJob> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public override string Name => "ExecuteScheduledActions";
    public override TimeSpan Interval => TimeSpan.FromMinutes(2);

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var maintenanceService = scope.ServiceProvider.GetRequiredService<IBackgroundMaintenanceService>();
        _logger.LogInformation("Iniciando job {Job}", Name);
        var result = await maintenanceService.ExecuteScheduledActionsAsync(cancellationToken);
        _logger.LogInformation("Job {Job} finalizado: {Message}", Name, result.Message ?? (result.Success ? "OK" : "Falha"));
    }
}
