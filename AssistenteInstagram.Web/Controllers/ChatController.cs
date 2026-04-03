using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Infrastructure.Options;
using AssistenteInstagram.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Web.Controllers;

[Authorize]
public class ChatController : Controller
{
    private readonly IInstagramAccountRepository _accountRepository;
    private readonly IInstagramChatService _chatService;
    private readonly InstagramOptions _instagramOptions;

    public ChatController(
        IInstagramAccountRepository accountRepository,
        IInstagramChatService chatService,
        IOptions<InstagramOptions> instagramOptions)
    {
        _accountRepository = accountRepository;
        _chatService = chatService;
        _instagramOptions = instagramOptions.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid? conversationId, CancellationToken cancellationToken)
    {
        var account = await ResolveAccountAsync(cancellationToken);
        if (account is null)
        {
            return View(CreateEmptyViewModel("Nenhuma conta do Instagram foi localizada para abrir o chat."));
        }

        if (conversationId.HasValue)
        {
            await _chatService.MarkConversationReadAsync(conversationId.Value, cancellationToken);
        }

        var dashboard = await _chatService.GetDashboardAsync(account.Id, conversationId, cancellationToken);
        return View(MapDashboard(dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(Guid conversationId, string message, CancellationToken cancellationToken)
    {
        var result = await _chatService.SendReplyAsync(conversationId, message, cancellationToken);
        TempData["ChatAlert"] = result.Message ?? (result.Success ? "Mensagem enviada." : "Não foi possível enviar a mensagem.");
        TempData["ChatAlertType"] = result.Success ? "success" : "danger";
        return RedirectToAction(nameof(Index), new { conversationId });
    }

    private async Task<AssistenteInstagram.Domain.Entities.InstagramAccount?> ResolveAccountAsync(CancellationToken cancellationToken)
    {
        var configuredExternalId = _instagramOptions.BusinessAccountId;
        if (!string.IsNullOrWhiteSpace(configuredExternalId))
        {
            var configured = await _accountRepository.GetByExternalIdAsync(configuredExternalId, cancellationToken);
            if (configured is not null)
            {
                return configured;
            }
        }

        return await _accountRepository.GetFirstAsync(cancellationToken);
    }

    private ChatViewModel MapDashboard(AssistenteInstagram.Application.DTOs.InstagramChatDashboard dashboard)
    {
        return new ChatViewModel
        {
            SelectedConversationId = dashboard.SelectedConversationId,
            UnreadCount = dashboard.UnreadCount,
            GeneratedAtLocal = dashboard.GeneratedAtLocal,
            Conversations = dashboard.Conversations.Select(conversation => new ChatConversationSummaryViewModel
            {
                ConversationId = conversation.ConversationId,
                ExternalUserId = conversation.ExternalUserId,
                DisplayName = conversation.DisplayName,
                LastMessagePreview = conversation.LastMessagePreview,
                LastMessageAtLocal = conversation.LastMessageAtLocal.ToString("dd/MM/yyyy HH:mm"),
                UnreadCount = conversation.UnreadCount,
                IsArchived = conversation.IsArchived
            }).ToArray(),
            SelectedConversation = dashboard.SelectedConversation is null
                ? null
                : new ChatConversationDetailViewModel
                {
                    ConversationId = dashboard.SelectedConversation.ConversationId,
                    ExternalUserId = dashboard.SelectedConversation.ExternalUserId,
                    DisplayName = dashboard.SelectedConversation.DisplayName,
                    Messages = dashboard.SelectedConversation.Messages.Select(message => new ChatMessageViewModel
                    {
                        MessageId = message.MessageId,
                        Direction = message.Direction,
                        Body = message.Body,
                        SentAtLocal = message.SentAtLocal.ToString("dd/MM/yyyy HH:mm"),
                        IsRead = message.IsRead,
                        IsOutbound = string.Equals(message.Direction, "Outbound", StringComparison.OrdinalIgnoreCase)
                    }).ToArray()
                },
            AlertMessage = TempData["ChatAlert"] as string,
            AlertType = TempData["ChatAlertType"] as string ?? "info"
        };
    }

    private static ChatViewModel CreateEmptyViewModel(string message)
    {
        return new ChatViewModel
        {
            AlertMessage = message,
            AlertType = "warning"
        };
    }
}
