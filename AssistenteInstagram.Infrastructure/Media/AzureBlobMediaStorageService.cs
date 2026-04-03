using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Interfaces;
using AssistenteInstagram.Infrastructure.Options;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssistenteInstagram.Infrastructure.Media;

public sealed class AzureBlobMediaStorageService : IMediaStorageService
{
    private readonly StorageOptions _options;
    private readonly ILogger<AzureBlobMediaStorageService> _logger;
    private BlobContainerClient? _containerClient;

    public AzureBlobMediaStorageService(IOptions<StorageOptions> options, ILogger<AzureBlobMediaStorageService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> UploadAsync(string filePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Caminho do arquivo inválido.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Arquivo não encontrado para upload.", filePath);
        }

        var containerClient = await GetContainerClientAsync(cancellationToken);

        var blobName = BuildBlobName(filePath);
        var blobClient = containerClient.GetBlobClient(blobName);

        await using var stream = File.OpenRead(filePath);
        await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = GetContentType(filePath) }, cancellationToken: cancellationToken);

        _logger.LogInformation("Arquivo {File} enviado para {BlobUri}", filePath, blobClient.Uri);
        return blobClient.Uri.ToString();
    }

    private async Task<BlobContainerClient> GetContainerClientAsync(CancellationToken cancellationToken)
    {
        if (_containerClient is not null)
        {
            return _containerClient;
        }

        if (string.IsNullOrWhiteSpace(_options.ConnectionString) || string.IsNullOrWhiteSpace(_options.ContainerName))
        {
            throw new InvalidOperationException("Configuração de Storage ausente. Defina Storage:ConnectionString e Storage:ContainerName.");
        }

        var client = new BlobContainerClient(_options.ConnectionString, _options.ContainerName);
        await client.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);
        _containerClient = client;
        return client;
    }

    private static string BuildBlobName(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        return $"{DateTime.UtcNow:yyyy/MM/dd}/{Guid.NewGuid():N}_{fileName}";
    }

    private static string GetContentType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            _ => "application/octet-stream"
        };
    }
}
