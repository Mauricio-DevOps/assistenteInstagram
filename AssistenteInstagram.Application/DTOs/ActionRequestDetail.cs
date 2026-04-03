using System;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Application.DTOs;

public sealed record ActionRequestDetail(
    Guid Id,
    string ActionType,
    ActionRequestStatus Status,
    DateTime CreatedAt,
    Guid UserId,
    Guid InstagramAccountId,
    string Payload);
