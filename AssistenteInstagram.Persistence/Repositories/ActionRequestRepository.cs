using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Domain.Enums;
using AssistenteInstagram.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace AssistenteInstagram.Persistence.Repositories;

public sealed class ActionRequestRepository : IActionRequestRepository
{
    private readonly AppDbContext _context;

    public ActionRequestRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ActionRequest actionRequest, CancellationToken cancellationToken)
    {
        await _context.ActionRequests.AddAsync(actionRequest, cancellationToken);
    }

    public void Update(ActionRequest actionRequest)
    {
        TrackChildEntities(actionRequest);

        var entry = _context.Entry(actionRequest);
        if (entry.State == EntityState.Detached)
        {
            _context.ActionRequests.Attach(actionRequest);
        }
    }

    public void AddExecution(ActionExecution execution)
    {
        _context.ActionExecutions.Add(execution);
    }

    private void TrackChildEntities(ActionRequest actionRequest)
    {
        foreach (var decision in actionRequest.Decisions)
        {
            var entry = _context.Entry(decision);
            if (entry.State == EntityState.Detached)
            {
                _context.ApprovalDecisions.Add(decision);
            }
        }

        foreach (var execution in actionRequest.Executions)
        {
            var entry = _context.Entry(execution);
            if (entry.State == EntityState.Detached)
            {
                _context.ActionExecutions.Add(execution);
            }
        }
    }

    public Task<ActionRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _context.ActionRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<ActionRequest?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _context.ActionRequests
            .Include(x => x.Decisions)
            .Include(x => x.Executions)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<ActionRequest>> GetByStatusAsync(ActionRequestStatus status, CancellationToken cancellationToken)
    {
        var results = await _context.ActionRequests
            .AsNoTracking()
            .Where(x => x.Status == status)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return results;
    }
}
