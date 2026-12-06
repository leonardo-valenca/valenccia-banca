using Domain.Catalog;

namespace Application.Abstractions.Persistence
{
    // Scoped to the store of the signed in user: categories of other stores are never returned.
    public interface ICategoryRepository
    {
        Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken);

        Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        // Ignores case, as the unique index in the database does.
        Task<bool> NameExistsAsync(string name, Guid? exceptCategoryId, CancellationToken cancellationToken);

        void Add(Category category);
    }
}
