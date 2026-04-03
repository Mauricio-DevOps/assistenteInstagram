using System;

namespace AssistenteInstagram.Application.DTOs;

public sealed record ActionExecutionInput(Guid ActionRequestId, bool ExecutedSuccessfully, string? FailureReason, string? Details);
