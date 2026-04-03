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
        if (!string.Equals(mode, "subscribe", System.StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest();
        }

        if (string.IsNullOrWhiteSpace(_instagramOptions.WebhookVerifyToken) ||
            !string.Equals(verifyToken, _instagramOptions.WebhookVerifyToken, System.StringComparison.Ordinal))
        {
            return Forbid();
        }

        return Content(challenge ?? string.Empty);
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync();
        var result = await _chatService.ProcessWebhookAsync(payload, cancellationToken);

        if (!result.Success)
        {
            _logger.LogWarning("Webhook do Instagram não processado: {Message}", result.Message);
            return BadRequest(result.Message);
        }

        return Ok();
    }
}
