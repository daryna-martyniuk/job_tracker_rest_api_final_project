namespace Application.Common.Interfaces.Repositories;

public interface IFileStorage
{
    Task Save(string path, Stream content, CancellationToken cancellationToken);
    Task DeleteDirectory(string directory,  CancellationToken cancellationToken);
}