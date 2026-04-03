using System;
using System.IO;
using System.Linq;
using System.Threading;
using AssistenteInstagram.Application.Common;
using AssistenteInstagram.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace AssistenteInstagram.Infrastructure.Media;

public sealed class MediaFileOrganizer : IMediaFileOrganizer
{
    private readonly ILogger<MediaFileOrganizer> _logger;

    public MediaFileOrganizer(ILogger<MediaFileOrganizer> logger)
    {
        _logger = logger;
    }

    public MediaFileMoveResult MovePair(string photoPath, string textPath, string targetFolder)
    {
        if (string.IsNullOrWhiteSpace(targetFolder))
        {
            throw new InvalidOperationException("Pasta de destino inválida.");
        }

        Directory.CreateDirectory(targetFolder);

        var movedPhoto = MoveIfExists(photoPath, targetFolder);
        var movedText = MoveIfExists(textPath, targetFolder);

        return new MediaFileMoveResult(movedPhoto, movedText);
    }

    public int MoveFolderContents(string sourceFolder, string targetFolder, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sourceFolder))
        {
            throw new InvalidOperationException("Pasta de origem inválida.");
        }

        if (string.IsNullOrWhiteSpace(targetFolder))
        {
            throw new InvalidOperationException("Pasta de destino inválida.");
        }

        if (!Directory.Exists(sourceFolder))
        {
            return 0;
        }

        Directory.CreateDirectory(targetFolder);

        var moved = 0;
        foreach (var file in Directory.EnumerateFiles(sourceFolder, "*.*", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            MoveIfExists(file, targetFolder);
            moved++;
        }

        return moved;
    }

    private string MoveIfExists(string path, string targetFolder)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("Caminho do arquivo inválido.");
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Arquivo não encontrado para movimentação.", path);
        }

        var destination = GetUniqueDestinationPath(targetFolder, Path.GetFileName(path));
        _logger.LogInformation("Movendo arquivo {Source} para {Destination}", path, destination);
        File.Move(path, destination);
        return destination;
    }

    private static string GetUniqueDestinationPath(string folder, string fileName)
    {
        var safeName = string.IsNullOrWhiteSpace(fileName) ? Guid.NewGuid().ToString("N") : fileName;
        var destination = Path.Combine(folder, safeName);
        if (!File.Exists(destination))
        {
            return destination;
        }

        var nameWithoutExt = Path.GetFileNameWithoutExtension(safeName);
        var extension = Path.GetExtension(safeName);
        return Path.Combine(folder, $"{nameWithoutExt}_{DateTime.UtcNow:HHmmssfff}_{Guid.NewGuid():N}{extension}");
    }
}
