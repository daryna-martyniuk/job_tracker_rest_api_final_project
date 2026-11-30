namespace Application.Common.Interfaces.Common;

public interface  IAppTransaction : IAsyncDisposable
{
    Task Commit(CancellationToken cancellationToken);
    Task Rollback(CancellationToken cancellationToken);
}