using AssistenteInstagram.Web.Options;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Web.Services;

public sealed class AdminAuthService : IAdminAuthService
{
    private readonly AdminUserOptions _options;

    public AdminAuthService(IOptions<AdminUserOptions> options)
    {
        _options = options.Value;
    }

    public Task<bool> ValidateCredentialsAsync(string username, string password, CancellationToken cancellationToken)
    {
        var isValid = string.Equals(username?.Trim(), _options.Username, StringComparison.OrdinalIgnoreCase)
            && string.Equals(password, _options.Password, StringComparison.Ordinal);

        return Task.FromResult(isValid);
    }
}
