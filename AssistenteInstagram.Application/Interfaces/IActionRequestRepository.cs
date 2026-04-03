using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Application.Interfaces;

public interface IActionRequestRepository
{
    Task AddAsync(ActionRequest actionRequest, CancellationToken cancellationToken);
    void Update(ActionRequest actionRequest);
    void AddExecution(ActionExecution execution);
    Task<ActionRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ActionRequest?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ActionRequest>> GetByStatusAsync(ActionRequestStatus status, CancellationToken cancellationToken);
}
