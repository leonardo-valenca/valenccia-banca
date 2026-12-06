using Application.Abstractions.Persistence;
using Domain.Stores;

namespace Infrastructure.Persistence.Repositories
{
    internal sealed class StoreRepository(AppDbContext dbContext) : IStoreRepository
    {
        public async Task<Store?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await dbContext.Stores.FindAsync([id], cancellationToken);
        }

        public void Add(Store store)
        {
            dbContext.Stores.Add(store);
        }
    }
}
