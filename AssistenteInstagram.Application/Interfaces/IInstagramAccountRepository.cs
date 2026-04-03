using System;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Domain.Entities;

namespace AssistenteInstagram.Application.Interfaces;

public interface IInstagramAccountRepository
{
    Task<InstagramAccount?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken);
    Task<InstagramAccount?> GetFirstAsync(CancellationToken cancellationToken);
}
