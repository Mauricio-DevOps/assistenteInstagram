using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Application.Services;

public sealed class BackgroundMaintenanceService : IBackgroundMaintenanceService
{
    private readonly IActionRequestRepository _actionRequestRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<BackgroundMaintenanceService> _logger;

    public BackgroundMaintenanceService(
        IActionRequestRepository actionRequestRepository,
        IUnitOfWork unitOfWork,
        ILogger<BackgroundMaintenanceService> logger)
    {
        _actionRequestRepository = actionRequestRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> ExpirePendingApprovalsAsync(CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var pending = await _actionRequestRepository.GetByStatusAsync(ActionRequestStatus.PendingApproval, cancellationToken);
        var expiredCount = 0;

        foreach (var request in pending)
        {
            if (request.IsExpired(utcNow))
            {
                request.Expire(utcNow);
                _actionRequestRepository.Update(request);
                expiredCount++;
            }
        }

        if (expiredCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var message = expiredCount == 0
            ? "Nenhuma solicitação precisou ser expirada."
            : $"{expiredCount} solicitações expiradas automaticamente.";

        _logger.LogInformation("{Message}", message);
        return Result.Ok(message);
    }

    public Task<Result> RefreshExpiringTokensAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Verificando tokens próximos do vencimento (base ainda não implementada).");
        return Task.FromResult(Result.Ok("Verificação de tokens concluída."));
    }

    public Task<Result> ExecuteScheduledActionsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processando ações agendadas (placeholder aguardando integrações reais).");
        return Task.FromResult(Result.Ok("Execução agendada concluída."));
    }
}
