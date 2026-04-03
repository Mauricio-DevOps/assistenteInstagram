using System;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class ApprovalDecision : AuditableEntity
{
    private ApprovalDecision()
    {
    }

    public Guid ActionRequestId { get; private set; }
    public Guid ApproverId { get; private set; }
    public ApprovalDecisionStatus Status { get; private set; } = ApprovalDecisionStatus.Pending;
    public string Comments { get; private set; } = string.Empty;
    public DateTime DecidedAtUtc { get; private set; }

    public ActionRequest? ActionRequest { get; private set; }

    public static ApprovalDecision Approve(Guid requestId, Guid approverId, string? comments, DateTime utcNow)
    {
        return Create(requestId, approverId, ApprovalDecisionStatus.Approved, comments, utcNow);
    }

    public static ApprovalDecision Reject(Guid requestId, Guid approverId, string? comments, DateTime utcNow)
    {
        return Create(requestId, approverId, ApprovalDecisionStatus.Rejected, comments, utcNow);
    }

    private static ApprovalDecision Create(Guid requestId, Guid approverId, ApprovalDecisionStatus status, string? comments, DateTime utcNow)
    {
        if (requestId == Guid.Empty)
        {
            throw new ArgumentException("Solicitação inválida.", nameof(requestId));
        }

        if (approverId == Guid.Empty)
        {
            throw new ArgumentException("Aprovador inválido.", nameof(approverId));
        }

        return new ApprovalDecision
        {
            ActionRequestId = requestId,
            ApproverId = approverId,
            Status = status,
            Comments = comments?.Trim() ?? string.Empty,
            DecidedAtUtc = utcNow
        };
    }
}
