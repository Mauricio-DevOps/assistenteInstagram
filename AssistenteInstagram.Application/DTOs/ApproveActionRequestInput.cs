using System;

namespace AssistenteInstagram.Application.DTOs;

public sealed record ApproveActionRequestInput(Guid ActionRequestId, Guid ApproverId, string? Comments);
