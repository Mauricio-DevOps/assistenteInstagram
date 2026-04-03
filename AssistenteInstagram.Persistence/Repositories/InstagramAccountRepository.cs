using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace AssistenteInstagram.Persistence.Repositories;

public sealed class InstagramAccountRepository : IInstagramAccountRepository
{
    private readonly AppDbContext _context;

    public InstagramAccountRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<InstagramAccount?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(externalId))
        {
            return Task.FromResult<InstagramAccount?>(null);
        }

        return _context.InstagramAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ExternalId == externalId, cancellationToken);
    }

    public Task<InstagramAccount?> GetFirstAsync(CancellationToken cancellationToken)
    {
        return _context.InstagramAccounts
            .AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
