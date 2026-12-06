using Application.Abstractions.Persistence;
using Domain.Common;

namespace Application.Tests;

// Runs transactional operations directly and records how each one ended.
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCalls { get; private set; }

    public int CommittedTransactions { get; private set; }

    public int RolledBackTransactions { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveChangesCalls++;
        return Task.FromResult(0);
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
        where TResult : Result
    {
        var result = await operation(cancellationToken);

        if (result.IsSuccess)
            CommittedTransactions++;
        else
            RolledBackTransactions++;

        return result;
    }
}
