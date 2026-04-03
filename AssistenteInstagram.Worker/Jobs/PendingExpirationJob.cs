using System;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Worker.Jobs;

public sealed class PendingExpirationJob : BackgroundJobBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PendingExpirationJob> _logger;

    public PendingExpirationJob(IServiceProvider serviceProvider, ILogger<PendingExpirationJob> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public override string Name => "ExpirePendingApprovals";
    public override TimeSpan Interval => TimeSpan.FromMinutes(5);

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var maintenanceService = scope.ServiceProvider.GetRequiredService<IBackgroundMaintenanceService>();
        _logger.LogInformation("Iniciando job {Job}", Name);
        var result = await maintenanceService.ExpirePendingApprovalsAsync(cancellationToken);
        _logger.LogInformation("Job {Job} finalizado: {Message}", Name, result.Message ?? (result.Success ? "OK" : "Falha"));
    }
}
