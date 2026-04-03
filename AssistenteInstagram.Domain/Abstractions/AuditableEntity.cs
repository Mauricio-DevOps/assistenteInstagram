using System;

namespace AssistenteInstagram.Domain.Abstractions;

public abstract class AuditableEntity : BaseEntity
{
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    public void Touch(DateTime? date = null)
    {
        UpdatedAt = date ?? DateTime.UtcNow;
    }
}
