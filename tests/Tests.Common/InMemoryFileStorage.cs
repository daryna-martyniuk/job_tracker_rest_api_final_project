using System.Collections.Concurrent;
using Application.Common.Interfaces.Repositories;
using LanguageExt;

namespace Tests.Common;

public class InMemoryFileStorage : IFileStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new();

    public IReadOnlyCollection<string> Paths => _files.Keys.ToArray();

    public bool Exists(string path) => _files.ContainsKey(path);

    public byte[]? GetBytes(string path) => _files.TryGetValue(path, out var bytes) ? bytes : null;

    public async Task Save(string path, Stream content, CancellationToken cancellationToken)
    {
        using var memory = new MemoryStream();
        await content.CopyToAsync(memory, cancellationToken);

        _files[path] = memory.ToArray();
    }

    public Task<Option<Stream>> Open(string path, CancellationToken cancellationToken)
    {
        Option<Stream> result = _files.TryGetValue(path, out var bytes)
            ? Option<Stream>.Some(new MemoryStream(bytes))
            : Option<Stream>.None;

        return Task.FromResult(result);
    }

    public Task Delete(string path, CancellationToken cancellationToken)
    {
        _files.TryRemove(path, out _);

        return Task.CompletedTask;
    }

    public Task DeleteDirectory(string directory, CancellationToken cancellationToken)
    {
        var prefix = directory + "/";

        foreach (var path in _files.Keys.Where(x => x.StartsWith(prefix, StringComparison.Ordinal)))
        {
            _files.TryRemove(path, out _);
        }

        return Task.CompletedTask;
    }

    public void Clear() => _files.Clear();
}