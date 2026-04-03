using System.Threading;
using System.Threading.Tasks;

namespace AssistenteInstagram.Application.Interfaces;

public interface IMediaStorageService
{
    Task<string> UploadAsync(string filePath, CancellationToken cancellationToken);
}
