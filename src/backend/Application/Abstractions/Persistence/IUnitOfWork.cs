using Domain.Common;

namespace Application.Abstractions.Persistence
{
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);

        // Commits when the operation returns a success and rolls back when it returns a failure or throws.
        Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
            where TResult : Result;
    }
}
