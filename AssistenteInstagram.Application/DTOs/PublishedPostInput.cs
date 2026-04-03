using System;
using AssistenteInstagram.Domain.Enums;

namespace AssistenteInstagram.Application.DTOs;

public sealed class PublishedPostInput
{
    public Guid ActionRequestId { get; init; }
    public Guid InstagramAccountId { get; init; }
    public string Caption { get; init; } = string.Empty;
    public string? MediaUrl { get; init; }
    public string? ExternalMediaId { get; init; }
    public string? Permalink { get; init; }
    public PublishedPostMediaType MediaType { get; init; } = PublishedPostMediaType.Unknown;
    public DateTime PublishedAtUtc { get; init; }
}
