using System.Threading;
using System.Threading.Tasks;
using AssistenteInstagram.Application.Common;

namespace AssistenteInstagram.Application.Interfaces;

public interface IMediaFileOrganizer
{
    MediaFileMoveResult MovePair(string photoPath, string textPath, string targetFolder);
    int MoveFolderContents(string sourceFolder, string targetFolder, CancellationToken cancellationToken);
}
