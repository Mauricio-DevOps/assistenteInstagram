using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;

namespace AssistenteInstagram.Application.Interfaces;

public interface IActionRequestService
{
    Task<Result> CreateAsync(ActionRequestInput input, CancellationToken cancellationToken);
    Task<Result> ApproveAsync(ApproveActionRequestInput input, CancellationToken cancellationToken);
    Task<Result> RejectAsync(RejectActionRequestInput input, CancellationToken cancellationToken);
    Task<Result> RegisterExecutionAsync(ActionExecutionInput input, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ActionRequestSummary>> GetPendingAsync(CancellationToken cancellationToken);
    Task<ActionRequestDetail?> GetDetailAsync(Guid id, CancellationToken cancellationToken);
    Task<Result> UpdatePayloadAsync(Guid id, string payload, CancellationToken cancellationToken);
}
