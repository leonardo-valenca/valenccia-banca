using Application.Abstractions.Persistence;
using Domain.Catalog;

namespace Infrastructure.Persistence.Repositories
{
    internal sealed class ProductImportRepository(AppDbContext dbContext) : IProductImportRepository
    {
        public void Add(ProductImport productImport)
        {
            dbContext.ProductImports.Add(productImport);
        }
    }
}
