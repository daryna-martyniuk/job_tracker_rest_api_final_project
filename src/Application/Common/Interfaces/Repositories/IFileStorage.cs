using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IFileStorage
{
    Task Save(string path, Stream content, CancellationToken cancellationToken);
    Task<Option<Stream>> Open(string path, CancellationToken cancellationToken);
    Task Delete(string path, CancellationToken cancellationToken);
    Task DeleteDirectory(string directory, CancellationToken cancellationToken);
}