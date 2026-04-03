using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Persistence.Contexts;

namespace AssistenteInstagram.Persistence.DependencyInjection;

internal sealed class EntityFrameworkUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public EntityFrameworkUnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => _context.SaveChangesAsync(cancellationToken);
}
