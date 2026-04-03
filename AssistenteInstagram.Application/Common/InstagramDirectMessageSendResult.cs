namespace AssistenteInstagram.Application.Common;

public sealed record InstagramDirectMessageSendResult(
    bool Success,
    string? MessageId = null,
    string? RawResponse = null);
