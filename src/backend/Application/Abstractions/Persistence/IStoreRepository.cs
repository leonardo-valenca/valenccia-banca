using Domain.Stores;

namespace Application.Abstractions.Persistence
{
    public interface IStoreRepository
    {
        Task<Store?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        void Add(Store store);
    }
}
