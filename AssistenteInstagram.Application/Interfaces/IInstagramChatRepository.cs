using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Domain.Entities;

namespace AssistenteInstagram.Application.Interfaces;

public interface IInstagramChatRepository
{
    Task<InstagramConversation?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken);
    Task<InstagramConversation?> GetConversationByExternalUserIdAsync(Guid instagramAccountId, string externalUserId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<InstagramConversation>> GetConversationsAsync(Guid instagramAccountId, CancellationToken cancellationToken);
    Task AddConversationAsync(InstagramConversation conversation, CancellationToken cancellationToken);
    Task AddMessageAsync(InstagramDirectMessage message, CancellationToken cancellationToken);
    void UpdateConversation(InstagramConversation conversation);
}
