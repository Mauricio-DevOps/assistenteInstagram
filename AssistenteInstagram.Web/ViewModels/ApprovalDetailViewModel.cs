using System;

namespace AssistenteInstagram.Web.ViewModels;

public sealed class ApprovalDetailViewModel
{
    public Guid Id { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string AdditionalNotes { get; init; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public string PhotoPath { get; init; } = string.Empty;
    public string TextPath { get; init; } = string.Empty;
    public string BaseName { get; init; } = string.Empty;
    public bool SupportsMediaWorkflow { get; init; }
    public bool IsPending { get; init; }
    public bool CanRetryPublish { get; init; }
    public string? AlertMessage { get; init; }
}
