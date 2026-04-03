namespace AssistenteInstagram.Infrastructure.Options;

public sealed class InstagramOptions
{
    public string AccessToken { get; set; } = string.Empty;
    public string BusinessAccountId { get; set; } = string.Empty;
    public string? WebhookVerifyToken { get; set; }
    public string GraphApiBaseUrl { get; set; } = "https://graph.facebook.com/v25.0/";
}
