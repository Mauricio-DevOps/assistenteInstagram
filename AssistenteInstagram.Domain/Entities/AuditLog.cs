using System;
using AssistenteInstagram.Domain.Abstractions;

namespace AssistenteInstagram.Domain.Entities;

public class AuditLog : AuditableEntity
{
    public string EntityName { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public Guid? PerformedByUserId { get; private set; }
    public string Details { get; private set; } = string.Empty;

    public void Register(string entityName, Guid entityId, string action, Guid? performedByUserId, string details)
    {
        EntityName = entityName;
        EntityId = entityId;
        Action = action;
        PerformedByUserId = performedByUserId;
        Details = details;
        Touch();
    }
}
