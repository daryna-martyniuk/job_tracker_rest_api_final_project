namespace Application.Common.Interfaces.Common;

public interface ITransactionProvider
{
    Task<IAppTransaction> Begin(CancellationToken cancellationToken);
}