using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Infrastructure.Background;

public sealed class ActionRequestProcessor
{
    private readonly IActionRequestService _actionRequestService;
    private readonly ILogger<ActionRequestProcessor> _logger;

    public ActionRequestProcessor(IActionRequestService actionRequestService, ILogger<ActionRequestProcessor> logger)
    {
        _actionRequestService = actionRequestService;
        _logger = logger;
    }

    public async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        var pending = await _actionRequestService.GetPendingAsync(cancellationToken);
        foreach (var request in pending)
        {
            _logger.LogInformation("Processando solicitação {RequestId} do tipo {Type}", request.Id, request.ActionType);
        }
    }
}
