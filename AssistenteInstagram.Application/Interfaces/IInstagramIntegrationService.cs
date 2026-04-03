using System;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;

namespace AssistenteInstagram.Application.Interfaces;

public interface IInstagramIntegrationService
{
    Task<bool> ValidateCredentialsAsync(Guid instagramAccountId, CancellationToken cancellationToken);
    Task PublishPostAsync(Guid postDraftId, CancellationToken cancellationToken);
    Task<InstagramPublishResult> PublishMediaAsync(string photoPath, string caption, CancellationToken cancellationToken);
    Task<InstagramDirectMessageSendResult> SendDirectMessageAsync(string recipientId, string message, CancellationToken cancellationToken);
}
