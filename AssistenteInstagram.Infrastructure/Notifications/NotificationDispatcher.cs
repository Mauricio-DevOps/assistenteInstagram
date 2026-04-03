using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Infrastructure.Notifications;

public sealed class NotificationDispatcher
{
    private readonly ILogger<NotificationDispatcher> _logger;

    public NotificationDispatcher(ILogger<NotificationDispatcher> logger)
    {
        _logger = logger;
    }

    public Task DispatchAsync(Notification notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Enfileirando notificação {NotificationId} para {UserId}", notification.Id, notification.UserId);
        return Task.CompletedTask;
    }
}
