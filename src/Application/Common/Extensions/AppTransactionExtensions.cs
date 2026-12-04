using Application.Common.Interfaces.Common;

namespace Application.Common.Extensions;

public static class AppTransactionExtensions
{
    public static async Task TryRollback(this IAppTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.Rollback(cancellationToken);
        }
        catch
        {
        }
    }
}