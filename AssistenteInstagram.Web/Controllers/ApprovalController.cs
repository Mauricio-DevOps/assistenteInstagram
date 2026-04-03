using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Enums;
using AssistenteInstagram.Infrastructure.Options;
using AssistenteInstagram.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Web.Controllers;

[Authorize]
public class ApprovalController : Controller
{
    private readonly IActionRequestService _actionRequestService;
    private readonly IInstagramIntegrationService _instagramIntegrationService;
    private readonly IMediaFileOrganizer _mediaFileOrganizer;
    private readonly IPublishedPostService _publishedPostService;
    private readonly MediaAnalysisOptions _mediaAnalysisOptions;
    private readonly ILogger<ApprovalController> _logger;

    public ApprovalController(
        IActionRequestService actionRequestService,
        IInstagramIntegrationService instagramIntegrationService,
        IMediaFileOrganizer mediaFileOrganizer,
        IPublishedPostService publishedPostService,
        IOptions<MediaAnalysisOptions> mediaAnalysisOptions,
        ILogger<ApprovalController> logger)
    {
        _actionRequestService = actionRequestService;
        _instagramIntegrationService = instagramIntegrationService;
        _mediaFileOrganizer = mediaFileOrganizer;
        _publishedPostService = publishedPostService;
        _mediaAnalysisOptions = mediaAnalysisOptions.Value;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var pending = await _actionRequestService.GetPendingAsync(cancellationToken);
        var items = pending
            .Select(item => new PendingRequestViewModel
            {
                Id = item.Id,
                ActionType = item.ActionType,
                Status = item.Status.ToString(),
                CreatedAt = item.CreatedAt
            })
            .ToList();

        var vm = new ApprovalListViewModel { Items = items };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var detail = await _actionRequestService.GetDetailAsync(id, cancellationToken);
        if (detail is null)
        {
            TempData["Alert"] = "Solicitação não encontrada ou já processada.";
            return RedirectToAction(nameof(Index));
        }

        var payload = detail.ActionType == ActionRequestTypes.MediaFolderAnalysis
            ? MediaPostPayloadSerializer.TryDeserialize(detail.Payload)
            : null;

        var viewModel = new ApprovalDetailViewModel
        {
            Id = detail.Id,
            ActionType = detail.ActionType,
            Status = detail.Status.ToString(),
            CreatedAt = detail.CreatedAt,
            AdditionalNotes = payload is null
                ? "Conteúdo detalhado indisponível para este tipo de solicitação."
                : "Revise o texto, ajuste se necessário e aprove para publicar a imagem.",
            Caption = payload?.Caption ?? string.Empty,
            PhotoPath = payload?.PhotoPath ?? string.Empty,
            TextPath = payload?.TextPath ?? string.Empty,
            BaseName = payload?.BaseName ?? string.Empty,
            SupportsMediaWorkflow = payload is not null,
            IsPending = detail.Status == ActionRequestStatus.PendingApproval,
            CanRetryPublish = detail.Status == ActionRequestStatus.Approved
                && payload is not null
                && !await _publishedPostService.HasPublishedPostAsync(detail.Id, cancellationToken),
            AlertMessage = TempData["Alert"] as string
        };

        ViewBag.AlertType = TempData["AlertType"] as string ?? "info";
        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCaption(Guid id, string caption, CancellationToken cancellationToken)
    {
        var detail = await _actionRequestService.GetDetailAsync(id, cancellationToken);
        if (detail is null)
        {
            TempData["Alert"] = "Solicitação não encontrada.";
            TempData["AlertType"] = "danger";
            return RedirectToAction(nameof(Details), new { id });
        }

        var payload = MediaPostPayloadSerializer.TryDeserialize(detail.Payload);
        if (payload is null)
        {
            TempData["Alert"] = "Esta solicitação não suporta alteração de legenda.";
            TempData["AlertType"] = "warning";
            return RedirectToAction(nameof(Details), new { id });
        }

        caption ??= string.Empty;
        if (!string.IsNullOrWhiteSpace(payload.TextPath))
        {
            try
            {
                System.IO.File.WriteAllText(payload.TextPath, caption);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao atualizar o arquivo de legenda {Path}", payload.TextPath);
            }
        }

        var updatedPayload = payload with { Caption = caption };
        var updateResult = await _actionRequestService.UpdatePayloadAsync(id, MediaPostPayloadSerializer.Serialize(updatedPayload), cancellationToken);
        TempData["Alert"] = updateResult.Message ?? (updateResult.Success ? "Legenda atualizada." : "Não foi possível atualizar a legenda.");
        TempData["AlertType"] = updateResult.Success ? "success" : "danger";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid id, string? comments, CancellationToken cancellationToken)
    {
        var detail = await _actionRequestService.GetDetailAsync(id, cancellationToken);
        if (detail is null)
        {
            TempData["Alert"] = "Solicitação não encontrada.";
            TempData["AlertType"] = "danger";
            return RedirectToAction(nameof(Index));
        }

        if (detail.Status != ActionRequestStatus.PendingApproval)
        {
            TempData["Alert"] = "A solicitação já foi processada.";
            TempData["AlertType"] = "warning";
            return RedirectToAction(nameof(Details), new { id });
        }

        var payload = MediaPostPayloadSerializer.TryDeserialize(detail.Payload);
        if (payload is null)
        {
            TempData["Alert"] = "Este tipo de solicitação não possui fluxo de publicação automatizado.";
            TempData["AlertType"] = "warning";
            return RedirectToAction(nameof(Details), new { id });
        }

        var approvalResult = await _actionRequestService.ApproveAsync(
            new ApproveActionRequestInput(id, detail.UserId, comments),
            cancellationToken);

        if (!approvalResult.Success)
        {
            TempData["Alert"] = approvalResult.Message ?? "Não foi possível aprovar.";
            TempData["AlertType"] = "danger";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var outcome = await PublishAndTrackAsync(detail, payload, isRetry: false, cancellationToken);
            TempData["Alert"] = outcome.Message;
            TempData["AlertType"] = outcome.Success ? "success" : "warning";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao publicar mídia {BaseName}", payload.BaseName);
            var details = string.IsNullOrWhiteSpace(ex.Message) ? "Erro desconhecido." : ex.Message;
            await MoveFilesToFailedAsync(id, payload, cancellationToken);
            TempData["Alert"] = $"Aprovado, porém ocorreu um erro durante a publicação: {details}";
            TempData["AlertType"] = "warning";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetryPublish(Guid id, CancellationToken cancellationToken)
    {
        var detail = await _actionRequestService.GetDetailAsync(id, cancellationToken);
        if (detail is null)
        {
            TempData["Alert"] = "Solicitação não encontrada.";
            TempData["AlertType"] = "danger";
            return RedirectToAction(nameof(Index));
        }

        if (detail.Status != ActionRequestStatus.Approved)
        {
            TempData["Alert"] = "Apenas solicitações aprovadas podem ser reenviadas.";
            TempData["AlertType"] = "warning";
            return RedirectToAction(nameof(Details), new { id });
        }

        var payload = MediaPostPayloadSerializer.TryDeserialize(detail.Payload);
        if (payload is null)
        {
            TempData["Alert"] = "Dados da publicação indisponíveis para reprocessamento.";
            TempData["AlertType"] = "warning";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (await _publishedPostService.HasPublishedPostAsync(id, cancellationToken))
        {
            TempData["Alert"] = "Essa solicitação já possui publicação registrada. O retry foi bloqueado para evitar duplicidade.";
            TempData["AlertType"] = "warning";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var outcome = await PublishAndTrackAsync(detail, payload, isRetry: true, cancellationToken);
            TempData["Alert"] = outcome.Message;
            TempData["AlertType"] = outcome.Success ? "success" : "warning";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao reenviar mídia {BaseName}", payload.BaseName);
            await MoveFilesToFailedAsync(id, payload, cancellationToken);
            TempData["Alert"] = $"Não foi possível reenviar a publicação: {ex.Message}";
            TempData["AlertType"] = "danger";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id, string? comments, CancellationToken cancellationToken)
    {
        var detail = await _actionRequestService.GetDetailAsync(id, cancellationToken);
        if (detail is null)
        {
            TempData["Alert"] = "Solicitação não encontrada.";
            TempData["AlertType"] = "danger";
            return RedirectToAction(nameof(Index));
        }

        var rejectResult = await _actionRequestService.RejectAsync(
            new RejectActionRequestInput(id, detail.UserId, comments),
            cancellationToken);

        TempData["Alert"] = rejectResult.Message ?? (rejectResult.Success ? "Solicitação rejeitada." : "Erro ao rejeitar.");
        TempData["AlertType"] = rejectResult.Success ? "info" : "danger";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<(bool Success, string Message)> PublishAndTrackAsync(
        ActionRequestDetail detail,
        MediaPostPayload payload,
        bool isRetry,
        CancellationToken cancellationToken)
    {
        var photoSource = payload.RemotePhotoUrl ?? payload.PhotoPath;
        var publishResult = await _instagramIntegrationService.PublishMediaAsync(photoSource, payload.Caption, cancellationToken);

        await _actionRequestService.RegisterExecutionAsync(
            new ActionExecutionInput(
                detail.Id,
                true,
                null,
                isRetry
                    ? $"Reprocessado automaticamente em {DateTime.UtcNow:O}"
                    : $"Publicado automaticamente em {DateTime.UtcNow:O}"),
            cancellationToken);

        string? trackingWarning = null;
        try
        {
            var movedPayload = await MoveFilesAsync(payload, _mediaAnalysisOptions.CompletedFolder, cancellationToken);
            await PersistPayloadAsync(detail.Id, movedPayload with { RemotePhotoUrl = photoSource }, cancellationToken);
        }
        catch (Exception ex)
        {
            trackingWarning = "A publicação foi concluída, mas não foi possível mover os arquivos para a pasta de concluídos.";
            _logger.LogWarning(ex, "Falha ao mover ou atualizar o payload da solicitação {Id} após publicação bem-sucedida.", detail.Id);
        }

        var publicationResult = await _publishedPostService.RegisterPublishedAsync(
            new PublishedPostInput
            {
                ActionRequestId = detail.Id,
                InstagramAccountId = detail.InstagramAccountId,
                Caption = payload.Caption,
                MediaUrl = photoSource,
                ExternalMediaId = publishResult.ExternalMediaId,
                Permalink = publishResult.Permalink,
                MediaType = PublishedPostMediaType.Image,
                PublishedAtUtc = DateTime.UtcNow
            },
            cancellationToken);

        if (!publicationResult.Success)
        {
            return (false, publicationResult.Message ?? "Publicação enviada, porém não foi possível registrar para métricas.");
        }

        var successMessage = isRetry
            ? "Publicação reprocessada com sucesso."
            : "Publicação aprovada e enviada para o Instagram.";

        return trackingWarning is null
            ? (true, successMessage)
            : (true, $"{successMessage} {trackingWarning}");
    }

    private async Task<MediaPostPayload> MoveFilesAsync(MediaPostPayload payload, string targetFolder, CancellationToken cancellationToken)
    {
        var moved = await Task.Run(() => _mediaFileOrganizer.MovePair(payload.PhotoPath, payload.TextPath, targetFolder), cancellationToken);
        return payload with
        {
            PhotoPath = moved.PhotoPath,
            TextPath = moved.TextPath
        };
    }

    private async Task PersistPayloadAsync(Guid actionRequestId, MediaPostPayload payload, CancellationToken cancellationToken)
    {
        var updateResult = await _actionRequestService.UpdatePayloadAsync(
            actionRequestId,
            MediaPostPayloadSerializer.Serialize(payload),
            cancellationToken);

        if (!updateResult.Success)
        {
            _logger.LogWarning("Não foi possível atualizar o payload da solicitação {Id}: {Message}", actionRequestId, updateResult.Message);
        }
    }

    private async Task MoveFilesToFailedAsync(Guid actionRequestId, MediaPostPayload payload, CancellationToken cancellationToken)
    {
        try
        {
            var movedPayload = await MoveFilesAsync(payload, _mediaAnalysisOptions.FailedFolder, cancellationToken);
            await PersistPayloadAsync(actionRequestId, movedPayload with { RemotePhotoUrl = payload.RemotePhotoUrl }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao mover os arquivos da solicitação {Id} para a pasta de falha.", actionRequestId);
        }
    }
}

