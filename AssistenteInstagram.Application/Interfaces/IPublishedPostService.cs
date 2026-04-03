using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;

namespace AssistenteInstagram.Application.Interfaces;

public interface IPublishedPostService
{
    Task<Result> RegisterPublishedAsync(PublishedPostInput input, CancellationToken cancellationToken);
    Task<PublishedPostDashboard> GetDashboardAsync(int take, CancellationToken cancellationToken);
    Task<bool> HasPublishedPostAsync(Guid actionRequestId, CancellationToken cancellationToken);
}
