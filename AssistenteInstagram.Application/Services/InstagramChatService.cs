using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Application.Services;

public sealed class InstagramChatService : IInstagramChatService
{
    private readonly IInstagramAccountRepository _accountRepository;
    private readonly IInstagramChatRepository _chatRepository;
    private readonly IInstagramIntegrationService _instagramIntegrationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<InstagramChatService> _logger;

    public InstagramChatService(
        IInstagramAccountRepository accountRepository,
        IInstagramChatRepository chatRepository,
        IInstagramIntegrationService instagramIntegrationService,
        IUnitOfWork unitOfWork,
        ILogger<InstagramChatService> logger)
    {
        _accountRepository = accountRepository;
        _chatRepository = chatRepository;
        _instagramIntegrationService = instagramIntegrationService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<InstagramChatDashboard> GetDashboardAsync(Guid instagramAccountId, Guid? conversationId, CancellationToken cancellationToken)
    {
        var conversations = await _chatRepository.GetConversationsAsync(instagramAccountId, cancellationToken);
        var selectedConversation = await ResolveSelectedConversationAsync(conversationId, conversations, cancellationToken);

        var summaries = conversations
            .OrderByDescending(x => x.LastMessageAtUtc)
            .Select(conversation => new InstagramChatThreadSummary
            {
                ConversationId = conversation.Id,
                ExternalUserId = conversation.ExternalUserId,
                DisplayName = conversation.DisplayName,
                LastMessagePreview = conversation.LastMessagePreview,
                LastMessageAtLocal = conversation.LastMessageAtUtc.ToLocalTime(),
                UnreadCount = conversation.UnreadCount,
                IsArchived = conversation.IsArchived
            })
            .ToArray();

        var unreadCount = summaries.Sum(x => x.UnreadCount);

        return new InstagramChatDashboard
        {
            SelectedConversationId = selectedConversation?.Id,
            Conversations = summaries,
            SelectedConversation = selectedConversation is null
                ? null
                : new InstagramChatConversationDetail
                {
                    ConversationId = selectedConversation.Id,
                    ExternalUserId = selectedConversation.ExternalUserId,
                    DisplayName = selectedConversation.DisplayName,
                    Messages = selectedConversation.Messages
                        .OrderBy(message => message.SentAtUtc)
                        .Select(message => new InstagramChatMessageDto
                        {
                            MessageId = message.Id,
                            Direction = message.Direction.ToString(),
                            Body = message.Body,
                            SentAtLocal = message.SentAtUtc.ToLocalTime(),
                            IsRead = message.IsRead
                        })
                        .ToArray()
                },
            UnreadCount = unreadCount,
            GeneratedAtLocal = DateTime.Now
        };
    }

    public async Task<Result> SendReplyAsync(Guid conversationId, string message, CancellationToken cancellationToken)
    {
        if (conversationId == Guid.Empty)
        {
            return Result.Fail("Conversa inválida.");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            return Result.Fail("Digite uma mensagem antes de enviar.");
        }

        var conversation = await _chatRepository.GetConversationAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return Result.Fail("Conversa não encontrada.");
        }

        try
        {
            var sendResult = await _instagramIntegrationService.SendDirectMessageAsync(
                conversation.ExternalUserId,
                message.Trim(),
                cancellationToken);

            if (!sendResult.Success)
            {
                var failureDetails = sendResult.FailureReason ?? "sem detalhe";
                if (!string.IsNullOrWhiteSpace(sendResult.RawResponse))
                {
                    failureDetails = $"{failureDetails}. Resposta: {TruncateForLog(sendResult.RawResponse, 500)}";
                }

                if (!string.IsNullOrWhiteSpace(sendResult.Diagnostics))
                {
                    failureDetails = $"{failureDetails}. Diagnóstico: {sendResult.Diagnostics}";
                }

                _logger.LogWarning(
                    "Falha ao enviar mensagem para a conversa {ConversationId}. Recipient: {RecipientId}. Motivo: {FailureReason}. Resposta: {RawResponse}. Diagnóstico: {Diagnostics}",
                    conversationId,
                    conversation.ExternalUserId,
                    sendResult.FailureReason ?? "sem detalhe",
                    TruncateForLog(sendResult.RawResponse),
                    sendResult.Diagnostics ?? string.Empty);
                return Result.Fail($"Não foi possível enviar a mensagem pelo Instagram. {failureDetails}");
            }

            conversation.AddMessage(
                InstagramMessageDirection.Outbound,
                sendResult.MessageId ?? Guid.NewGuid().ToString("N"),
                message.Trim(),
                DateTime.UtcNow,
                true,
                sendResult.RawResponse);

            conversation.MarkRead();
            _chatRepository.UpdateConversation(conversation);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok("Mensagem enviada com sucesso.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar mensagem para a conversa {ConversationId}", conversationId);
            return Result.Fail(ex.Message);
        }
    }

    public async Task<Result> ProcessWebhookAsync(string payload, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return Result.Fail("Payload vazio.");
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            if (!root.TryGetProperty("entry", out var entryArray) || entryArray.ValueKind != JsonValueKind.Array)
            {
                return Result.Ok("Webhook ignorado.");
            }

            var processed = 0;
            foreach (var entry in entryArray.EnumerateArray())
            {
                if (!entry.TryGetProperty("messaging", out var messagingArray) || messagingArray.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var eventElement in messagingArray.EnumerateArray())
                {
                    processed += await ProcessMessagingEventAsync(eventElement, payload, cancellationToken);
                }
            }

            if (processed == 0)
            {
                return Result.Ok("Webhook recebido sem mensagens processáveis.");
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Ok($"{processed} mensagem(ns) processada(s).");
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Falha ao interpretar webhook do Instagram.");
            return Result.Fail("Webhook inválido.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao processar webhook do Instagram.");
            return Result.Fail(ex.Message);
        }
    }

    public async Task<Result> MarkConversationReadAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var conversation = await _chatRepository.GetConversationAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return Result.Fail("Conversa não encontrada.");
        }

        conversation.MarkRead();
        _chatRepository.UpdateConversation(conversation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Conversa marcada como lida.");
    }

    private async Task<int> ProcessMessagingEventAsync(JsonElement eventElement, string rawPayload, CancellationToken cancellationToken)
    {
        var senderId = ReadString(eventElement, "sender", "id");
        var recipientId = ReadString(eventElement, "recipient", "id");
        var messageId = ReadString(eventElement, "message", "mid")
            ?? ReadString(eventElement, "message", "id")
            ?? ReadString(eventElement, "mid")
            ?? Guid.NewGuid().ToString("N");
        var text = ReadString(eventElement, "message", "text");
        var timestamp = ReadLong(eventElement, "timestamp");
        var sentAtUtc = timestamp is null
            ? DateTime.UtcNow
            : DateTimeOffset.FromUnixTimeMilliseconds(timestamp.Value).UtcDateTime;

        if (string.IsNullOrWhiteSpace(senderId) || string.IsNullOrWhiteSpace(recipientId))
        {
            return 0;
        }

        var account = await ResolveAccountAsync(recipientId, cancellationToken);
        if (account is null)
        {
            _logger.LogWarning("Webhook recebido para conta Instagram {RecipientId}, mas nenhuma conta interna foi localizada.", recipientId);
            return 0;
        }

        var body = text;
        if (string.IsNullOrWhiteSpace(body))
        {
            body = ReadString(eventElement, "message", "attachments", "0", "type") is not null
                ? "[Anexo recebido]"
                : "[Mensagem sem texto]";
        }

        var existingConversation = await _chatRepository.GetConversationByExternalUserIdAsync(account.Id, senderId, cancellationToken);
        var conversation = existingConversation ?? InstagramConversation.Open(account.Id, senderId, senderId, sentAtUtc);

        if (conversation.Messages.Any(message => string.Equals(message.ExternalMessageId, messageId, StringComparison.OrdinalIgnoreCase)))
        {
            return 0;
        }

        conversation.AddMessage(
            InstagramMessageDirection.Inbound,
            messageId,
            body,
            sentAtUtc,
            false,
            rawPayload);

        if (existingConversation is null)
        {
            await _chatRepository.AddConversationAsync(conversation, cancellationToken);
        }
        else
        {
            _chatRepository.UpdateConversation(conversation);
        }

        return 1;
    }

    private async Task<InstagramConversation?> ResolveSelectedConversationAsync(Guid? conversationId, IReadOnlyCollection<InstagramConversation> conversations, CancellationToken cancellationToken)
    {
        InstagramConversation? selected = null;

        if (conversationId.HasValue)
        {
            selected = await _chatRepository.GetConversationAsync(conversationId.Value, cancellationToken);
        }

        selected ??= conversations
            .OrderByDescending(x => x.UnreadCount)
            .ThenByDescending(x => x.LastMessageAtUtc)
            .FirstOrDefault();

        return selected;
    }

    private async Task<InstagramAccount?> ResolveAccountAsync(string externalAccountId, CancellationToken cancellationToken)
    {
        var account = await _accountRepository.GetByExternalIdAsync(externalAccountId, cancellationToken);
        if (account is not null)
        {
            return account;
        }

        return await _accountRepository.GetFirstAsync(cancellationToken);
    }

    private static string? ReadString(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var segment in path)
        {
            if (current.ValueKind == JsonValueKind.Object && current.TryGetProperty(segment, out var child))
            {
                current = child;
                continue;
            }

            if (current.ValueKind == JsonValueKind.Array && int.TryParse(segment, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
            {
                if (index >= 0 && index < current.GetArrayLength())
                {
                    current = current[index];
                    continue;
                }
            }

            return null;
        }

        return current.ValueKind == JsonValueKind.String ? current.GetString() : current.ToString();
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

    private static long? ReadLong(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var segment in path)
        {
            if (current.ValueKind == JsonValueKind.Object && current.TryGetProperty(segment, out var child))
            {
                current = child;
                continue;
            }

            return null;
        }

        return current.TryGetInt64(out var value) ? value : null;
    }
}
