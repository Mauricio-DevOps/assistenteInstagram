using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;

namespace AssistenteInstagram.Application.Interfaces;

public interface IPublishedPostMetricsSyncService
{
    Task<Result> RefreshAsync(CancellationToken cancellationToken);
}
