using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.DTOs;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Domain.Enums;
using AssistenteInstagram.Infrastructure.Options;
using AssistenteInstagram.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Infrastructure.Media;

public sealed class FileSystemMediaAnalysisService : IMediaAnalysisService
{
    private readonly IActionRequestService _actionRequestService;
    private readonly AppDbContext _context;
    private readonly IMediaFileOrganizer _fileOrganizer;
    private readonly IMediaStorageService _mediaStorageService;
    private readonly ILogger<FileSystemMediaAnalysisService> _logger;
    private readonly MediaAnalysisOptions _options;
    private readonly HashSet<string> _imageExtensions;

    public FileSystemMediaAnalysisService(
        IActionRequestService actionRequestService,
        AppDbContext context,
        IMediaFileOrganizer fileOrganizer,
        IMediaStorageService mediaStorageService,
        IOptions<MediaAnalysisOptions> options,
        ILogger<FileSystemMediaAnalysisService> logger)
    {
        _actionRequestService = actionRequestService;
        _context = context;
        _fileOrganizer = fileOrganizer;
        _mediaStorageService = mediaStorageService;
        _logger = logger;
        _options = options.Value;
        _imageExtensions = new HashSet<string>(
            _options.SupportedExtensions?.Select(x => x.ToLowerInvariant())
            ?? new[] { ".jpg", ".jpeg", ".png" },
            StringComparer.OrdinalIgnoreCase);
    }

    public async Task<Result> AnalyzeAsync(CancellationToken cancellationToken)
    {
        var foldersResult = EnsureFolders();
        if (!foldersResult.Success)
        {
            return foldersResult;
        }

        var watchFolder = _options.WatchFolder.Trim();
        var completedFolder = _options.CompletedFolder.Trim();
        var failedFolder = _options.FailedFolder.Trim();

        if (!Directory.Exists(watchFolder))
        {
            return Result.Fail($"A pasta configurada nÃ£o existe: {watchFolder}.");
        }

        var instagramAccount = await _context.InstagramAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (instagramAccount is null)
        {
            return Result.Fail("Nenhuma conta do Instagram estÃ¡ cadastrada para receber publicaÃ§Ãµes.");
        }

        var existingBaseNames = await LoadExistingBaseNamesAsync(cancellationToken);
        var candidates = DiscoverCandidates(watchFolder);
        var created = 0;

        foreach (var candidate in candidates)
        {
            if (!existingBaseNames.Add(candidate.BaseName))
            {
                _logger.LogInformation("SolicitaÃ§Ã£o para {BaseName} jÃ¡ existe e serÃ¡ ignorada.", candidate.BaseName);
                try
                {
                    await MoveToFailureAsync(candidate.PhotoPath, candidate.TextPath, failedFolder, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Falha ao mover arquivos duplicados de {BaseName} para a pasta de falha.", candidate.BaseName);
                }
                continue;
            }

            try
            {
                var prepared = _fileOrganizer.MovePair(candidate.PhotoPath, candidate.TextPath, completedFolder);

                string remotePhotoUrl;
                try
                {
                    remotePhotoUrl = await _mediaStorageService.UploadAsync(prepared.PhotoPath, cancellationToken);
                }
                catch (Exception ex)
                {
                    await MoveToFailureAsync(prepared.PhotoPath, prepared.TextPath, failedFolder, cancellationToken);
                    _logger.LogError(ex, "Falha ao enviar a imagem {Photo}", prepared.PhotoPath);
                    continue;
                }

                var payload = new MediaPostPayload(
                    candidate.BaseName,
                    prepared.PhotoPath,
                    prepared.TextPath,
                    remotePhotoUrl,
                    candidate.Caption,
                    DateTime.UtcNow);

                var createResult = await _actionRequestService.CreateAsync(
                    new ActionRequestInput(
                        instagramAccount.UserId,
                        instagramAccount.Id,
                        ActionRequestTypes.MediaFolderAnalysis,
                        MediaPostPayloadSerializer.Serialize(payload)),
                    cancellationToken);

                if (!createResult.Success)
                {
                    await MoveToFailureAsync(prepared.PhotoPath, prepared.TextPath, failedFolder, cancellationToken);
                    _logger.LogWarning("Falha ao criar solicitaÃ§Ã£o para {BaseName}: {Message}", candidate.BaseName, createResult.Message);
                    continue;
                }

                created++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao processar arquivo {BaseName}", candidate.BaseName);
                try
                {
                    await MoveToFailureAsync(candidate.PhotoPath, candidate.TextPath, failedFolder, cancellationToken);
                }
                catch (Exception moveEx)
                {
                    _logger.LogError(moveEx, "Falha ao mover arquivos de {BaseName} para a pasta de falha.", candidate.BaseName);
                }
            }
        }

        if (created == 0)
        {
            return Result.Ok("Nenhum novo conteÃºdo encontrado para anÃ¡lise.");
        }

        return Result.Ok($"{created} solicitaÃ§Ã£o(Ãµes) criada(s) a partir da pasta monitorada.");
    }

    public async Task<Result> ReprocessFailedAsync(CancellationToken cancellationToken)
    {
        var foldersResult = EnsureFolders();
        if (!foldersResult.Success)
        {
            return foldersResult;
        }

        var watchFolder = _options.WatchFolder.Trim();
        var failedFolder = _options.FailedFolder.Trim();

        if (!Directory.Exists(failedFolder))
        {
            return Result.Ok("NÃ£o hÃ¡ pasta de falha configurada ou ela ainda nÃ£o existe.");
        }

        var moved = _fileOrganizer.MoveFolderContents(failedFolder, watchFolder, cancellationToken);
        if (moved == 0)
        {
            return Result.Ok("Nenhum arquivo na pasta de falha para reprocessar.");
        }

        var analyzeResult = await AnalyzeAsync(cancellationToken);
        if (!analyzeResult.Success)
        {
            return analyzeResult;
        }

        return Result.Ok($"Reprocessamento iniciado para {moved} arquivo(s) da pasta de falha.");
    }

    private Result EnsureFolders()
    {
        var watchFolder = _options.WatchFolder?.Trim();
        var completedFolder = _options.CompletedFolder?.Trim();
        var failedFolder = _options.FailedFolder?.Trim();

        if (string.IsNullOrWhiteSpace(watchFolder))
        {
            return Result.Fail("Pasta de anÃ¡lise nÃ£o configurada.");
        }

        if (string.IsNullOrWhiteSpace(completedFolder))
        {
            return Result.Fail("Pasta de anÃ¡lise concluÃ­da nÃ£o configurada.");
        }

        if (string.IsNullOrWhiteSpace(failedFolder))
        {
            return Result.Fail("Pasta de anÃ¡lise falha nÃ£o configurada.");
        }

        Directory.CreateDirectory(watchFolder);
        Directory.CreateDirectory(completedFolder);
        Directory.CreateDirectory(failedFolder);
        return Result.Ok();
    }

    private async Task MoveToFailureAsync(string photoPath, string textPath, string failedFolder, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _fileOrganizer.MovePair(photoPath, textPath, failedFolder);
        await Task.CompletedTask;
    }

    private async Task<HashSet<string>> LoadExistingBaseNamesAsync(CancellationToken cancellationToken)
    {
        var requests = await _context.ActionRequests
            .AsNoTracking()
            .Where(x => x.ActionType == ActionRequestTypes.MediaFolderAnalysis && x.Status != ActionRequestStatus.Rejected)
            .Select(x => x.Payload)
            .ToListAsync(cancellationToken);

        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var payload in requests)
        {
            var parsed = MediaPostPayloadSerializer.TryDeserialize(payload);
            if (!string.IsNullOrWhiteSpace(parsed?.BaseName))
            {
                set.Add(parsed!.BaseName);
            }
        }

        return set;
    }

    private IReadOnlyCollection<MediaCandidate> DiscoverCandidates(string folder)
    {
        var result = new List<MediaCandidate>();
        var lookup = new Dictionary<string, CandidateBuilder>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.TopDirectoryOnly))
        {
            var baseName = Path.GetFileNameWithoutExtension(file);
            if (string.IsNullOrWhiteSpace(baseName))
            {
                continue;
            }

            if (!lookup.TryGetValue(baseName, out var builder))
            {
                builder = new CandidateBuilder(baseName);
                lookup[baseName] = builder;
            }

            var extension = Path.GetExtension(file);
            if (_imageExtensions.Contains(extension))
            {
                builder.PhotoPath = file;
            }
            else if (extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
            {
                builder.TextPath = file;
            }
        }

        foreach (var candidate in lookup.Values)
        {
            if (candidate.PhotoPath is null || candidate.TextPath is null)
            {
                continue;
            }

            var caption = TryReadCaption(candidate.TextPath);
            if (caption is null)
            {
                continue;
            }

            result.Add(new MediaCandidate(candidate.BaseName, candidate.PhotoPath, candidate.TextPath, caption));
        }

        return result;
    }

    private string? TryReadCaption(string textPath)
    {
        try
        {
            var caption = File.ReadAllText(textPath).Trim();
            return caption;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "NÃ£o foi possÃ­vel ler o arquivo de legenda {TextPath}", textPath);
            return null;
        }
    }

    private sealed record MediaCandidate(string BaseName, string PhotoPath, string TextPath, string Caption);

    private sealed class CandidateBuilder
    {
        public CandidateBuilder(string baseName)
        {
            BaseName = baseName;
        }

        public string BaseName { get; }
        public string? PhotoPath { get; set; }
        public string? TextPath { get; set; }
    }
}
