using Application.Abstractions.Persistence;
using Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    // The query filter in AppDbContext limits every query here to the current store.
    internal sealed class CategoryRepository(AppDbContext dbContext) : ICategoryRepository
    {
        public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken)
        {
            return await dbContext.Categories.OrderBy(c => c.Name).ToListAsync(cancellationToken);
        }

        public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }

        public Task<bool> NameExistsAsync(string name, Guid? exceptCategoryId, CancellationToken cancellationToken)
        {
            return dbContext.Categories.AnyAsync(c => c.Name == name && c.Id != exceptCategoryId, cancellationToken);
        }

        public void Add(Category category)
        {
            dbContext.Categories.Add(category);
        }
    }
}
