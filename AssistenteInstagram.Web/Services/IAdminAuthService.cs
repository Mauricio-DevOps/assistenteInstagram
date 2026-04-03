using System.Threading;
using System.Threading.Tasks;

namespace AssistenteInstagram.Web.Services;

public interface IAdminAuthService
{
    Task<bool> ValidateCredentialsAsync(string username, string password, CancellationToken cancellationToken);
}
