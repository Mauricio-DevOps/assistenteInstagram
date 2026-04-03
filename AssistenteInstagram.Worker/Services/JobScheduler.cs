using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Worker.Jobs;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Worker.Services;

public sealed class JobScheduler
{
    private readonly ILogger<JobScheduler> _logger;
    private readonly Dictionary<string, DateTimeOffset> _nextRuns = new();

    public JobScheduler(ILogger<JobScheduler> logger)
    {
        _logger = logger;
    }

    public async Task RunAsync(IEnumerable<BackgroundJobBase> jobs, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var job in jobs)
        {
            if (!_nextRuns.TryGetValue(job.Name, out var nextRun))
            {
                nextRun = DateTimeOffset.MinValue;
            }

            if (now < nextRun)
            {
                continue;
            }

            try
            {
                _logger.LogInformation("Disparando job {Job} (intervalo {Interval})", job.Name, job.Interval);
                await job.ExecuteAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao executar job {Job}", job.Name);
            }
            finally
            {
                _nextRuns[job.Name] = DateTimeOffset.UtcNow.Add(job.Interval);
            }
        }
    }
}
