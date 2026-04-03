using System;
using System.Collections.Generic;
using System.Linq;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class ActionRequest : AuditableEntity, IAggregateRoot
{
    public const int ApprovalExpiryWindowHours = 48;

    private readonly List<ApprovalDecision> _decisions = new();
    private readonly List<ActionExecution> _executions = new();

    private ActionRequest()
    {
    }

    public Guid UserId { get; private set; }
    public Guid InstagramAccountId { get; private set; }
    public string ActionType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public ActionRequestStatus Status { get; private set; } = ActionRequestStatus.PendingApproval;
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }

    public User? User { get; private set; }
    public InstagramAccount? InstagramAccount { get; private set; }

    public IReadOnlyCollection<ApprovalDecision> Decisions => _decisions.AsReadOnly();
    public IReadOnlyCollection<ActionExecution> Executions => _executions.AsReadOnly();

    public static ActionRequest Submit(Guid userId, Guid instagramAccountId, string actionType, string payload, DateTime utcNow)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Usuário inválido.", nameof(userId));
        }

        if (instagramAccountId == Guid.Empty)
        {
            throw new ArgumentException("Conta do Instagram inválida.", nameof(instagramAccountId));
        }

        if (string.IsNullOrWhiteSpace(actionType))
        {
            throw new ArgumentException("Tipo de ação obrigatório.", nameof(actionType));
        }

        return new ActionRequest
        {
            UserId = userId,
            InstagramAccountId = instagramAccountId,
            ActionType = actionType.Trim(),
            Payload = payload ?? string.Empty,
            Status = ActionRequestStatus.PendingApproval,
            RequestedAtUtc = utcNow,
            ExpiresAtUtc = utcNow.AddHours(ApprovalExpiryWindowHours)
        };
    }

    public bool IsExpired(DateTime referenceUtc) => referenceUtc >= ExpiresAtUtc;

    public ApprovalDecision Approve(Guid approverId, string? comments, DateTime utcNow)
    {
        EnsurePendingForDecision(utcNow);

        var decision = ApprovalDecision.Approve(Id, approverId, comments, utcNow);
        _decisions.Add(decision);
        Status = ActionRequestStatus.Approved;
        Touch(utcNow);
        return decision;
    }

    public ApprovalDecision Reject(Guid approverId, string? comments, DateTime utcNow)
    {
        EnsurePendingForDecision(utcNow);

        var decision = ApprovalDecision.Reject(Id, approverId, comments, utcNow);
        _decisions.Add(decision);
        Status = ActionRequestStatus.Rejected;
        Touch(utcNow);
        return decision;
    }

    public void Expire(DateTime utcNow)
    {
        if (Status != ActionRequestStatus.PendingApproval)
        {
            return;
        }

        if (IsExpired(utcNow))
        {
            Status = ActionRequestStatus.Expired;
            Touch(utcNow);
        }
    }

    public ActionExecution StartExecution(DateTime utcNow)
    {
        EnsureApprovedForExecution(utcNow);
        var execution = ActionExecution.Start(Id, utcNow);
        _executions.Add(execution);
        Touch(utcNow);
        return execution;
    }

    public void CompleteExecution(ActionExecution execution, DateTime utcNow, string? details = null)
    {
        EnsureExecutionBelongsToRequest(execution);
        execution.MarkCompleted(utcNow, details);
        Status = ActionRequestStatus.Completed;
        Touch(utcNow);
    }

    public void RegisterTechnicalFailure(ActionExecution execution, string reason, DateTime utcNow)
    {
        EnsureExecutionBelongsToRequest(execution);
        execution.MarkFailed(reason, utcNow);
        Touch(utcNow);
    }

    public ActionExecution? GetLatestExecution() => _executions.OrderByDescending(e => e.StartedAtUtc).FirstOrDefault();

    public void UpdatePayload(string payload)
    {
        Payload = payload ?? string.Empty;
        Touch();
    }

    private void EnsurePendingForDecision(DateTime utcNow)
    {
        if (Status == ActionRequestStatus.Rejected)
        {
            throw new InvalidOperationException("A solicitação já foi rejeitada.");
        }

        if (Status == ActionRequestStatus.Approved)
        {
            throw new InvalidOperationException("A solicitação já foi aprovada.");
        }

        if (Status != ActionRequestStatus.PendingApproval)
        {
            throw new InvalidOperationException("A solicitação não está aguardando aprovação.");
        }

        if (IsExpired(utcNow))
        {
            Status = ActionRequestStatus.Expired;
            throw new InvalidOperationException("A solicitação expirou e precisa ser reaberta.");
        }
    }

    private void EnsureApprovedForExecution(DateTime utcNow)
    {
        if (Status == ActionRequestStatus.Rejected)
        {
            throw new InvalidOperationException("Solicitações rejeitadas não podem ser executadas.");
        }

        if (Status == ActionRequestStatus.PendingApproval)
        {
            throw new InvalidOperationException("A solicitação ainda não foi aprovada.");
        }

        if (Status == ActionRequestStatus.Expired || IsExpired(utcNow))
        {
            Status = ActionRequestStatus.Expired;
            throw new InvalidOperationException("Solicitações expiradas não podem ser executadas.");
        }

        if (Status == ActionRequestStatus.Completed)
        {
            throw new InvalidOperationException("Solicitação já concluída.");
        }
    }

    private void EnsureExecutionBelongsToRequest(ActionExecution execution)
    {
        if (execution.ActionRequestId != Id)
        {
            throw new InvalidOperationException("Execução não pertence à solicitação informada.");
        }

        if (!_executions.Contains(execution))
        {
            _executions.Add(execution);
        }
    }
}
