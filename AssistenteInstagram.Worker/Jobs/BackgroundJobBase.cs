using System;
using System.Threading;
using System.Threading.Tasks;

namespace AssistenteInstagram.Worker.Jobs;

public abstract class BackgroundJobBase
{
    public abstract string Name { get; }
    public abstract TimeSpan Interval { get; }

    public virtual Task ExecuteAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
