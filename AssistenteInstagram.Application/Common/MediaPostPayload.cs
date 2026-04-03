using System;
using System.Text.Json;

namespace AssistenteInstagram.Application.Common;

public sealed record MediaPostPayload(
    string BaseName,
    string PhotoPath,
    string TextPath,
    string? RemotePhotoUrl,
    string Caption,
    DateTime DiscoveredAtUtc);

public static class MediaPostPayloadSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public static string Serialize(MediaPostPayload payload) => JsonSerializer.Serialize(payload, Options);

    public static MediaPostPayload? TryDeserialize(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<MediaPostPayload>(payload, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
