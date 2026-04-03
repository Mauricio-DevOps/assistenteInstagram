using System;

namespace AssistenteInstagram.Application.DTOs;

public sealed record RejectActionRequestInput(Guid ActionRequestId, Guid ApproverId, string? Comments);
