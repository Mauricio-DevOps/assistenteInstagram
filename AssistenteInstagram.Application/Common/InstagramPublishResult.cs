namespace AssistenteInstagram.Application.Common;

public sealed record InstagramPublishResult(
    string CreationId,
    string? ExternalMediaId,
    string? Permalink);
