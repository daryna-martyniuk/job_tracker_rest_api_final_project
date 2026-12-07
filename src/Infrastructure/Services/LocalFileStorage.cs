using Application.Common.Interfaces.Repositories;
using LanguageExt;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class LocalFileStorage(IOptions<FileStorageSettings> options) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(options.Value.RootPath);
    public async Task Save(string path, Stream content, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var file = File.Create(fullPath);
        await content.CopyToAsync(file, cancellationToken);
    }
    
    public Task<Option<Stream>> Open(string path, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(path);

        Option<Stream> result = File.Exists(fullPath)
            ? File.OpenRead(fullPath)
            : Option<Stream>.None;

        return Task.FromResult(result);
    }
    public Task Delete(string path, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(path);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
    
    public Task DeleteDirectory(string directory, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(directory);
        if (Directory.Exists(fullPath))
        {
            Directory.Delete(fullPath, true);
        }
        return Task.CompletedTask;
    }

    private string ResolvePath(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Path is outside of the storage root.");
        }
        return fullPath;
    }
}