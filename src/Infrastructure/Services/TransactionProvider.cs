using Application.Common.Interfaces.Common;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Services;

public class TransactionProvider(ApplicationDbContext context) : ITransactionProvider
{
    public async Task<IAppTransaction> Begin(CancellationToken cancellationToken)
    {
        var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        return new AppTransaction(transaction);
    }
}

public class AppTransaction(IDbContextTransaction transaction) : IAppTransaction
{
    public Task Commit(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);
    public Task Rollback(CancellationToken cancellationToken) => transaction.RollbackAsync(cancellationToken);
    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}