using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Worker.Jobs;
using AssistenteInstagram.Worker.Services;

namespace AssistenteInstagram.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly JobScheduler _scheduler;
    private readonly IReadOnlyCollection<BackgroundJobBase> _jobs;

    public Worker(ILogger<Worker> logger, JobScheduler scheduler, IEnumerable<BackgroundJobBase> jobs)
    {
        _logger = logger;
        _scheduler = scheduler;
        _jobs = jobs.ToList();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Worker iniciado com {JobCount} jobs registrados.", _jobs.Count);
        while (!stoppingToken.IsCancellationRequested)
        {
            await _scheduler.RunAsync(_jobs, stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}
