using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssistenteInstagram.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IActionRequestService _actionRequestService;
    private readonly IMediaAnalysisService _mediaAnalysisService;

    public DashboardController(IActionRequestService actionRequestService, IMediaAnalysisService mediaAnalysisService)
    {
        _actionRequestService = actionRequestService;
        _mediaAnalysisService = mediaAnalysisService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var pending = await _actionRequestService.GetPendingAsync(cancellationToken);
        var pendingViewModels = pending
            .Select(item => new PendingRequestViewModel
            {
                Id = item.Id,
                ActionType = item.ActionType,
                Status = item.Status.ToString(),
                CreatedAt = item.CreatedAt
            })
            .ToList();

        var viewModel = new DashboardViewModel
        {
            PendingCount = pendingViewModels.Count,
            PendingRequests = pendingViewModels
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Analyze(CancellationToken cancellationToken)
    {
        var result = await _mediaAnalysisService.AnalyzeAsync(cancellationToken);
        TempData["DashboardAlert"] = result.Message ?? (result.Success ? "Processo concluído." : "Falha ao executar a análise.");
        TempData["DashboardAlertType"] = result.Success ? "success" : "danger";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReprocessFailed(CancellationToken cancellationToken)
    {
        var result = await _mediaAnalysisService.ReprocessFailedAsync(cancellationToken);
        TempData["DashboardAlert"] = result.Message ?? (result.Success ? "Reprocessamento concluído." : "Falha ao reprocessar arquivos.");
        TempData["DashboardAlertType"] = result.Success ? "success" : "danger";
        return RedirectToAction(nameof(Index));
    }
}
