using System;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Application.DTOs;

public sealed record ActionRequestSummary(Guid Id, string ActionType, ActionRequestStatus Status, DateTime CreatedAt);
