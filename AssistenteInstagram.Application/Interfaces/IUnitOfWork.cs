using System.Threading;
using System.Threading.Tasks;

namespace AssistenteInstagram.Application.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
