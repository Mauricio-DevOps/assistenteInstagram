using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace AssistenteInstagram.Persistence.Repositories;

public sealed class PublishedPostRepository : IPublishedPostRepository
{
    private readonly AppDbContext _context;

    public PublishedPostRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(PublishedPost publishedPost, CancellationToken cancellationToken)
    {
        await _context.PublishedPosts.AddAsync(publishedPost, cancellationToken);
    }

    public void Update(PublishedPost publishedPost)
    {
        TrackMetrics(publishedPost);

        var entry = _context.Entry(publishedPost);
        if (entry.State == EntityState.Detached)
        {
            _context.PublishedPosts.Attach(publishedPost);
        }
    }

    public Task<PublishedPost?> GetByActionRequestIdAsync(Guid actionRequestId, CancellationToken cancellationToken)
    {
        return _context.PublishedPosts
            .Include(x => x.Metrics)
            .FirstOrDefaultAsync(x => x.ActionRequestId == actionRequestId, cancellationToken);
    }

    public Task<PublishedPost?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _context.PublishedPosts
            .Include(x => x.Metrics)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<PublishedPost>> GetAllAsync(CancellationToken cancellationToken)
    {
        var query = _context.PublishedPosts
            .Include(x => x.Metrics)
            .OrderByDescending(x => x.PublishedAtUtc);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<PublishedPost>> GetRecentAsync(int take, CancellationToken cancellationToken)
    {
        var query = _context.PublishedPosts
            .AsNoTracking()
            .Include(x => x.Metrics)
            .OrderByDescending(x => x.PublishedAtUtc)
            .Take(take <= 0 ? 25 : take);

        return await query.ToListAsync(cancellationToken);
    }

    private void TrackMetrics(PublishedPost publishedPost)
    {
        foreach (var metric in publishedPost.Metrics)
        {
            var entry = _context.Entry(metric);
            if (entry.State == EntityState.Detached)
            {
                _context.PublishedPostMetrics.Add(metric);
            }
        }
    }
}
