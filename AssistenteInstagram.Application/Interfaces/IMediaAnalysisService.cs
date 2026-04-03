using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;

namespace AssistenteInstagram.Application.Interfaces;

public interface IMediaAnalysisService
{
    Task<Result> AnalyzeAsync(CancellationToken cancellationToken);
    Task<Result> ReprocessFailedAsync(CancellationToken cancellationToken);
}
