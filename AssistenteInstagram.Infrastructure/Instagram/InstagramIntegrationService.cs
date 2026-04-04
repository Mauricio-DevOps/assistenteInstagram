using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Security.Cryptography;
using System.Globalization;
using System.Text.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Infrastructure.Instagram;

public sealed class InstagramIntegrationService : IInstagramIntegrationService
{
    private readonly HttpClient _httpClient;
    private readonly InstagramOptions _options;
    private readonly ILogger<InstagramIntegrationService> _logger;

    public InstagramIntegrationService(
        HttpClient httpClient,
        IOptions<InstagramOptions> options,
        ILogger<InstagramIntegrationService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    private string BaseApiUrl => string.IsNullOrWhiteSpace(_options.GraphApiBaseUrl)
        ? "https://graph.facebook.com/v25.0"
        : _options.GraphApiBaseUrl.TrimEnd('/');

    private string InstagramMessagesApiUrl => string.IsNullOrWhiteSpace(_options.InstagramMessagesApiBaseUrl)
        ? "https://graph.instagram.com/v25.0"
        : _options.InstagramMessagesApiBaseUrl.TrimEnd('/');

    private string AccessToken => NormalizeAccessToken(_options.AccessToken);

    private bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.AccessToken) &&
        !string.IsNullOrWhiteSpace(_options.BusinessAccountId);

    public async Task<bool> ValidateCredentialsAsync(Guid instagramAccountId, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            _logger.LogWarning("Configurações do Instagram não informadas. Validação ignorada.");
            return false;
        }

        var url = $"{BaseApiUrl}/{_options.BusinessAccountId}?fields=id,username&access_token={AccessToken}";
        var response = await _httpClient.GetAsync(url, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation("Conta do Instagram {Account} validada com sucesso.", instagramAccountId);
            return true;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogWarning("Falha ao validar conta do Instagram. Status: {Status}. Corpo: {Body}", response.StatusCode, body);
        return false;
    }

    public Task PublishPostAsync(Guid postDraftId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Publicação agendada {PostDraft} ainda não está integrada ao Instagram Graph API.", postDraftId);
        return Task.CompletedTask;
    }

    public async Task<InstagramDirectMessageSendResult> SendDirectMessageAsync(string recipientId, string message, CancellationToken cancellationToken)
    {
        EnsureConfigured();

        if (string.IsNullOrWhiteSpace(recipientId))
        {
            throw new ArgumentException("Identificador do destinatário inválido.", nameof(recipientId));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Mensagem inválida.", nameof(message));
        }

        var messagingAccessToken = await ResolveMessagingAccessTokenAsync(cancellationToken);
        var diagnostics = BuildTokenDiagnostics(recipientId, message, messagingAccessToken);

        var endpoint = $"{InstagramMessagesApiUrl}/{_options.BusinessAccountId}/messages";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", messagingAccessToken);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                recipient = new { id = recipientId },
                message = new { text = message }
            }),
            Encoding.UTF8,
            "application/json");

        HttpResponseMessage response;
        string payload;

        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
            payload = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "Falha de rede ao enviar DM do Instagram. Endpoint: {Endpoint}. Recipient: {RecipientId}. BusinessAccountId: {BusinessAccountId}. Diagnostics: {Diagnostics}",
                endpoint,
                recipientId,
                _options.BusinessAccountId,
                diagnostics);
            return new InstagramDirectMessageSendResult(false, null, ex.Message, ex.Message, diagnostics);
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Falha ao enviar mensagem direta do Instagram. Endpoint: {Endpoint}. Recipient: {RecipientId}. BusinessAccountId: {BusinessAccountId}. Status: {Status}. Reason: {Reason}. Corpo: {Body}. Diagnostics: {Diagnostics}",
                endpoint,
                recipientId,
                _options.BusinessAccountId,
                (int)response.StatusCode,
                response.ReasonPhrase,
                TruncateForLog(payload),
                diagnostics);
            return new InstagramDirectMessageSendResult(false, null, payload, $"{(int)response.StatusCode} {response.ReasonPhrase}", diagnostics);
        }

        string? messageId = null;
        try
        {
            using var document = JsonDocument.Parse(payload);
            messageId = TryGetString(document.RootElement, "message_id")
                ?? TryGetString(document.RootElement, "mid")
                ?? TryGetString(document.RootElement, "id");
        }
        catch (JsonException)
        {
            // Mantém a resposta bruta para depuração.
        }

        if (string.IsNullOrWhiteSpace(messageId))
        {
            _logger.LogWarning(
                "Envio de DM do Instagram respondeu com sucesso, mas sem identificador de mensagem. Endpoint: {Endpoint}. Recipient: {RecipientId}. BusinessAccountId: {BusinessAccountId}. Corpo: {Body}. Diagnostics: {Diagnostics}",
                endpoint,
                recipientId,
                _options.BusinessAccountId,
                TruncateForLog(payload),
                diagnostics);
        }

        return new InstagramDirectMessageSendResult(true, messageId, payload, null, diagnostics);
    }

    public async Task<InstagramPublishResult> PublishMediaAsync(string photoPath, string caption, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        var imageUrl = ResolveImageUrl(photoPath);
        _logger.LogInformation("Iniciando postagem de {Photo}", imageUrl);

        var creationId = await CreateMediaContainerAsync(imageUrl, caption ?? string.Empty, cancellationToken);
        var mediaId = await PublishContainerAsync(creationId, cancellationToken);
        var permalink = await GetMediaPermalinkAsync(mediaId, cancellationToken);

        _logger.LogInformation("Publicação concluída para {Photo}", imageUrl);
        return new InstagramPublishResult(creationId, mediaId, permalink);
    }

    private void EnsureConfigured()
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Token de acesso ou BusinessAccountId não configurados. Atualize appsettings:Instagram.");
        }
    }

    private static string ResolveImageUrl(string photoPath)
    {
        if (Uri.TryCreate(photoPath, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return uri.ToString();
        }

        if (File.Exists(photoPath))
        {
            throw new InvalidOperationException("O Instagram Graph API exige que a imagem esteja disponível por uma URL pública (http/https). Publique o arquivo em algum storage acessível e informe essa URL no payload.");
        }

        throw new InvalidOperationException("Caminho/URL da imagem inválido para publicação no Instagram.");
    }

    private async Task<string> CreateMediaContainerAsync(string imageUrl, string caption, CancellationToken cancellationToken)
    {
        var endpoint = $"{BaseApiUrl}/{_options.BusinessAccountId}/media";
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["image_url"] = imageUrl,
            ["caption"] = caption ?? string.Empty,
            ["access_token"] = AccessToken
        });

        var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Falha ao criar container de mídia. Status: {Status}. Corpo: {Body}", response.StatusCode, payload);
            throw new InvalidOperationException("Não foi possível criar o container de mídia no Instagram.");
        }

        using var document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("id", out var idProperty))
        {
            throw new InvalidOperationException("Resposta do Instagram não contém o identificador do container.");
        }

        return idProperty.GetString() ?? throw new InvalidOperationException("Identificador do container vazio.");
    }

    private async Task<string> PublishContainerAsync(string creationId, CancellationToken cancellationToken)
    {
        var endpoint = $"{BaseApiUrl}/{_options.BusinessAccountId}/media_publish";
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["creation_id"] = creationId,
            ["access_token"] = AccessToken
        });

        var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Falha ao publicar container {CreationId}. Status: {Status}. Corpo: {Body}", creationId, response.StatusCode, payload);
            throw new InvalidOperationException("Não foi possível publicar o conteúdo no Instagram.");
        }

        using var document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("id", out var idProperty))
        {
            throw new InvalidOperationException("Resposta de publicação não contém o identificador da mídia.");
        }

        return idProperty.GetString() ?? throw new InvalidOperationException("Identificador da mídia vazio.");
    }

    private async Task<string?> GetMediaPermalinkAsync(string mediaId, CancellationToken cancellationToken)
    {
        var endpoint = $"{BaseApiUrl}/{mediaId}?fields=permalink&access_token={AccessToken}";
        var response = await _httpClient.GetAsync(endpoint, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Não foi possível consultar o permalink da mídia {MediaId}. Status: {Status}. Corpo: {Body}", mediaId, response.StatusCode, payload);
            return null;
        }

        using var document = JsonDocument.Parse(payload);
        return document.RootElement.TryGetProperty("permalink", out var permalinkProperty)
            ? permalinkProperty.GetString()
            : null;
    }

    private static string? TryGetString(JsonElement element, string propertyName)
    {
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static string TruncateForLog(string? value, int maxLength = 1000)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Length <= maxLength
            ? value
            : value[..maxLength] + "...";
    }

    private string BuildTokenDiagnostics(string recipientId, string message, string messagingAccessToken)
    {
        var rawToken = _options.AccessToken ?? string.Empty;
        var normalizedToken = AccessToken;
        var rawFingerprint = ComputeFingerprint(rawToken);
        var normalizedFingerprint = ComputeFingerprint(normalizedToken);
        var messagingTokenFingerprint = ComputeFingerprint(messagingAccessToken);
        var resolvedAccessTokenSource = string.Equals(messagingTokenFingerprint, normalizedFingerprint, StringComparison.Ordinal)
            ? "ConfiguredToken"
            : "ResolvedPageToken";
        var tokenPrefix = normalizedToken.Length >= 8
            ? normalizedToken[..8]
            : normalizedToken;
        var tokenSuffix = normalizedToken.Length >= 4
            ? normalizedToken[^4..]
            : normalizedToken;

        return string.Join("; ", new[]
        {
            $"Endpoint={InstagramMessagesApiUrl}/{_options.BusinessAccountId}/messages",
            $"RecipientLength={recipientId?.Length ?? 0}",
            $"MessageLength={message?.Length ?? 0}",
            $"RawTokenLength={rawToken.Length}",
            $"NormalizedTokenLength={normalizedToken.Length}",
            $"RawTokenFingerprint={rawFingerprint}",
            $"NormalizedTokenFingerprint={normalizedFingerprint}",
            $"MessagingTokenLength={messagingAccessToken.Length}",
            $"MessagingTokenFingerprint={messagingTokenFingerprint}",
            $"TokenPrefix={tokenPrefix}",
            $"TokenSuffix={tokenSuffix}",
            $"HasBearerPrefix={rawToken.TrimStart().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)}",
            $"ContainsWhitespace={rawToken.Any(char.IsWhiteSpace)}",
            $"ContainsNewLine={rawToken.Contains('\n') || rawToken.Contains('\r')}",
            $"BusinessAccountId={_options.BusinessAccountId}",
            $"GraphApiBaseUrl={BaseApiUrl}",
            $"InstagramMessagesApiBaseUrl={InstagramMessagesApiUrl}",
            $"AccessTokenTransport=AuthorizationHeader",
            $"ResolvedAccessTokenSource={resolvedAccessTokenSource}"
        });
    }

    private async Task<string> ResolveMessagingAccessTokenAsync(CancellationToken cancellationToken)
    {
        var configuredToken = AccessToken;
        var endpoint = $"{BaseApiUrl}/me/accounts?fields=name,access_token,tasks,instagram_business_account&access_token={Uri.EscapeDataString(configuredToken)}";

        try
        {
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            var payload = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Não foi possível resolver o page access token. Status: {Status}. Corpo: {Body}",
                    response.StatusCode,
                    TruncateForLog(payload));
                return configuredToken;
            }

            using var document = JsonDocument.Parse(payload);
            if (!document.RootElement.TryGetProperty("data", out var dataArray) || dataArray.ValueKind != JsonValueKind.Array)
            {
                _logger.LogWarning("Resposta de /me/accounts não contém a lista de páginas esperada.");
                return configuredToken;
            }

            foreach (var page in dataArray.EnumerateArray())
            {
                var pageAccessToken = TryGetString(page, "access_token");
                if (string.IsNullOrWhiteSpace(pageAccessToken))
                {
                    continue;
                }

                var instagramBusinessAccountId = null as string;
                if (page.TryGetProperty("instagram_business_account", out var instagramBusinessAccountElement) &&
                    instagramBusinessAccountElement.ValueKind == JsonValueKind.Object &&
                    instagramBusinessAccountElement.TryGetProperty("id", out var instagramIdElement) &&
                    instagramIdElement.ValueKind == JsonValueKind.String)
                {
                    instagramBusinessAccountId = instagramIdElement.GetString();
                }
                if (string.IsNullOrWhiteSpace(instagramBusinessAccountId) ||
                    !string.Equals(instagramBusinessAccountId, _options.BusinessAccountId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var pageName = TryGetString(page, "name") ?? "desconhecida";
                _logger.LogInformation("Page access token resolvido para a página {PageName} vinculada ao Instagram {BusinessAccountId}.", pageName, _options.BusinessAccountId);
                return pageAccessToken;
            }

            _logger.LogWarning("Nenhuma página vinculada ao Instagram {BusinessAccountId} foi localizada em /me/accounts.", _options.BusinessAccountId);
            return configuredToken;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao resolver page access token. Será usado o token configurado.");
            return configuredToken;
        }
    }

    private static string ComputeFingerprint(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "empty";
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash.AsSpan(0, 8)).ToLowerInvariant();
    }

    private string NormalizeAccessToken(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return string.Empty;
        }

        var normalized = accessToken.Trim().Trim('"');
        if (normalized.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Access token configured with Bearer prefix. The prefix will be ignored.");
            normalized = normalized["Bearer ".Length..].Trim();
        }

        return normalized;
    }
}
