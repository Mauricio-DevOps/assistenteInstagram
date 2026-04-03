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

public sealed class InstagramChatRepository : IInstagramChatRepository
{
    private readonly AppDbContext _context;

    public InstagramChatRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<InstagramConversation?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        return _context.InstagramConversations
            .Include(x => x.Messages)
            .FirstOrDefaultAsync(x => x.Id == conversationId, cancellationToken);
    }

    public Task<InstagramConversation?> GetConversationByExternalUserIdAsync(Guid instagramAccountId, string externalUserId, CancellationToken cancellationToken)
    {
        return _context.InstagramConversations
            .Include(x => x.Messages)
            .FirstOrDefaultAsync(x => x.InstagramAccountId == instagramAccountId && x.ExternalUserId == externalUserId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<InstagramConversation>> GetConversationsAsync(Guid instagramAccountId, CancellationToken cancellationToken)
    {
        return await _context.InstagramConversations
            .AsNoTracking()
            .Include(x => x.Messages)
            .Where(x => x.InstagramAccountId == instagramAccountId)
            .OrderByDescending(x => x.LastMessageAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddConversationAsync(InstagramConversation conversation, CancellationToken cancellationToken)
    {
        await _context.InstagramConversations.AddAsync(conversation, cancellationToken);
    }

    public async Task AddMessageAsync(InstagramDirectMessage message, CancellationToken cancellationToken)
    {
        await _context.InstagramDirectMessages.AddAsync(message, cancellationToken);
    }

    public void UpdateConversation(InstagramConversation conversation)
    {
        var entry = _context.Entry(conversation);
        if (entry.State == EntityState.Detached)
        {
            _context.InstagramConversations.Attach(conversation);
        }
    }
}
