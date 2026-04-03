using System;
using AssistenteInstagram.Domain.Abstractions;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Domain.Entities;

public class ActionExecution : AuditableEntity
{
    private ActionExecution()
    {
    }

    public Guid ActionRequestId { get; private set; }
    public ActionExecutionStatus Status { get; private set; } = ActionExecutionStatus.NotStarted;
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public string? Details { get; private set; }

    public ActionRequest? ActionRequest { get; private set; }

    public static ActionExecution Start(Guid actionRequestId, DateTime utcNow)
    {
        if (actionRequestId == Guid.Empty)
        {
            throw new ArgumentException("Solicitação inválida.", nameof(actionRequestId));
        }

        var execution = new ActionExecution
        {
            ActionRequestId = actionRequestId,
            Status = ActionExecutionStatus.Running,
            StartedAtUtc = utcNow
        };

        execution.Touch(utcNow);
        return execution;
    }

    public void MarkCompleted(DateTime utcNow, string? details = null)
    {
        EnsureRunning();
        Status = ActionExecutionStatus.Completed;
        Details = details;
        CompletedAtUtc = utcNow;
        Touch(utcNow);
    }

    public void MarkFailed(string reason, DateTime utcNow)
    {
        EnsureRunning();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Informe o motivo da falha técnica.", nameof(reason));
        }

        Status = ActionExecutionStatus.Failed;
        Details = reason.Trim();
        CompletedAtUtc = utcNow;
        Touch(utcNow);
    }

    private void EnsureRunning()
    {
        if (Status != ActionExecutionStatus.Running)
        {
            throw new InvalidOperationException("A execução precisa estar em andamento.");
        }
    }
}
