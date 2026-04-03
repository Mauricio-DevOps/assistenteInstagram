using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Domain.Entities;

namespace AssistenteInstagram.Application.Interfaces;

public interface IPublishedPostRepository
{
    Task AddAsync(PublishedPost publishedPost, CancellationToken cancellationToken);
    void Update(PublishedPost publishedPost);
    Task<PublishedPost?> GetByActionRequestIdAsync(Guid actionRequestId, CancellationToken cancellationToken);
    Task<PublishedPost?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PublishedPost>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PublishedPost>> GetRecentAsync(int take, CancellationToken cancellationToken);
}
