using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;

namespace AssistenteInstagram.Application.Interfaces;

public interface IBackgroundMaintenanceService
{
    Task<Result> ExpirePendingApprovalsAsync(CancellationToken cancellationToken);
    Task<Result> RefreshExpiringTokensAsync(CancellationToken cancellationToken);
    Task<Result> ExecuteScheduledActionsAsync(CancellationToken cancellationToken);
}
