using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Infrastructure.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Web.Controllers;

[AllowAnonymous]
[Route("webhooks/instagram")]
public class InstagramWebhookController : Controller
{
    private readonly IInstagramChatService _chatService;
    private readonly InstagramOptions _instagramOptions;
    private readonly ILogger<InstagramWebhookController> _logger;

    public InstagramWebhookController(
        IInstagramChatService chatService,
        IOptions<InstagramOptions> instagramOptions,
        ILogger<InstagramWebhookController> logger)
    {
        _chatService = chatService;
        _instagramOptions = instagramOptions.Value;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        _logger.LogInformation(
            "Webhook verify request received. Scheme: {Scheme}. Host: {Host}. Path: {Path}. Query: {Query}. Mode: {Mode}. HasChallenge: {HasChallenge}",
            Request.Scheme,
            Request.Host.Value,
            Request.Path.Value,
            Request.QueryString.Value,
            mode,
            !string.IsNullOrWhiteSpace(challenge));

        if (!string.Equals(mode, "subscribe", System.StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Webhook verify rejected because mode was invalid: {Mode}", mode);
            return BadRequest();
        }

        if (string.IsNullOrWhiteSpace(_instagramOptions.WebhookVerifyToken) ||
            !string.Equals(verifyToken, _instagramOptions.WebhookVerifyToken, System.StringComparison.Ordinal))
        {
            _logger.LogWarning("Webhook verify rejected because verify token did not match.");
            return Forbid();
        }

        _logger.LogInformation("Webhook verify accepted.");
        return Content(challenge ?? string.Empty);
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync();
        payload ??= string.Empty;
        _logger.LogInformation(
            "Webhook payload received. Scheme: {Scheme}. Host: {Host}. Path: {Path}. ContentType: {ContentType}. Bytes: {Length}",
            Request.Scheme,
            Request.Host.Value,
            Request.Path.Value,
            Request.ContentType,
            payload?.Length ?? 0);

        var result = await _chatService.ProcessWebhookAsync(payload, cancellationToken);

        if (!result.Success)
        {
            _logger.LogWarning("Webhook do Instagram não processado: {Message}", result.Message);
            return BadRequest(result.Message);
        }

        return Ok();
    }
}
