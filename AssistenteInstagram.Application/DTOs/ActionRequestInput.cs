using System;

namespace AssistenteInstagram.Application.DTOs;

public sealed record ActionRequestInput(Guid UserId, Guid InstagramAccountId, string ActionType, string Payload);
