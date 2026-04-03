using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Application.Services;

public sealed class ActionRequestService : IActionRequestService
{
    private readonly IActionRequestRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ActionRequestService(IActionRequestRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> CreateAsync(ActionRequestInput input, CancellationToken cancellationToken)
    {
        try
        {
            var utcNow = DateTime.UtcNow;
            var actionRequest = ActionRequest.Submit(input.UserId, input.InstagramAccountId, input.ActionType, input.Payload, utcNow);
            await _repository.AddAsync(actionRequest, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("Solicitação enviada para aprovação.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Result.Fail(ex.Message);
        }
    }

    public async Task<Result> ApproveAsync(ApproveActionRequestInput input, CancellationToken cancellationToken)
    {
        var request = await _repository.GetDetailedByIdAsync(input.ActionRequestId, cancellationToken);
        if (request is null)
        {
            return Result.Fail("Solicitação não encontrada.");
        }

        try
        {
            request.Approve(input.ApproverId, input.Comments, DateTime.UtcNow);
            _repository.Update(request);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("Solicitação aprovada com sucesso.");
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fail(ex.Message);
        }
    }

    public async Task<Result> RejectAsync(RejectActionRequestInput input, CancellationToken cancellationToken)
    {
        var request = await _repository.GetDetailedByIdAsync(input.ActionRequestId, cancellationToken);
        if (request is null)
        {
            return Result.Fail("Solicitação não encontrada.");
        }

        try
        {
            request.Reject(input.ApproverId, input.Comments, DateTime.UtcNow);
            _repository.Update(request);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("Solicitação rejeitada.");
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fail(ex.Message);
        }
    }

    public async Task<Result> RegisterExecutionAsync(ActionExecutionInput input, CancellationToken cancellationToken)
    {
        var request = await _repository.GetDetailedByIdAsync(input.ActionRequestId, cancellationToken);
        if (request is null)
        {
            return Result.Fail("Solicitação não encontrada.");
        }

        try
        {
            var utcNow = DateTime.UtcNow;
            var execution = request.StartExecution(utcNow);
            _repository.AddExecution(execution);

            if (input.ExecutedSuccessfully)
            {
                request.CompleteExecution(execution, utcNow, input.Details);
                _repository.Update(request);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return Result.Ok("Execução registrada como concluída.");
            }

            var reason = string.IsNullOrWhiteSpace(input.FailureReason)
                ? "Falha técnica não informada."
                : input.FailureReason!;

            request.RegisterTechnicalFailure(execution, reason, utcNow);
            _repository.Update(request);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("Falha técnica registrada sem alterar a decisão humana.");
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fail(ex.Message);
        }
    }

    public async Task<IReadOnlyCollection<ActionRequestSummary>> GetPendingAsync(CancellationToken cancellationToken)
    {
        var pending = await _repository.GetByStatusAsync(ActionRequestStatus.PendingApproval, cancellationToken);
        return pending
            .Select(x => new ActionRequestSummary(x.Id, x.ActionType, x.Status, x.CreatedAt))
            .ToArray();
    }

    public async Task<ActionRequestDetail?> GetDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await _repository.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return null;
        }

        return new ActionRequestDetail(
            request.Id,
            request.ActionType,
            request.Status,
            request.CreatedAt,
            request.UserId,
            request.InstagramAccountId,
            request.Payload);
    }

    public async Task<Result> UpdatePayloadAsync(Guid id, string payload, CancellationToken cancellationToken)
    {
        var request = await _repository.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return Result.Fail("Solicitação não encontrada.");
        }

        if (request.Status is not (ActionRequestStatus.PendingApproval or ActionRequestStatus.Approved or ActionRequestStatus.Completed))
        {
            return Result.Fail("Apenas solicitações pendentes, aprovadas ou concluídas podem ser atualizadas.");
        }

        request.UpdatePayload(payload);
        _repository.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Conteúdo atualizado.");
    }
}
