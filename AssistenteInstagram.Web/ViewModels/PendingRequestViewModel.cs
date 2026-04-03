using System;

namespace AssistenteInstagram.Web.ViewModels;

public sealed class PendingRequestViewModel
{
    public Guid Id { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}
