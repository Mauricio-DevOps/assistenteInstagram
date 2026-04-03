using System;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;

namespace AssistenteInstagram.Application.Interfaces;

public interface IInstagramChatService
{
    Task<InstagramChatDashboard> GetDashboardAsync(Guid instagramAccountId, Guid? conversationId, CancellationToken cancellationToken);
    Task<Result> SendReplyAsync(Guid conversationId, string message, CancellationToken cancellationToken);
    Task<Result> ProcessWebhookAsync(string payload, CancellationToken cancellationToken);
    Task<Result> MarkConversationReadAsync(Guid conversationId, CancellationToken cancellationToken);
}
