using Domain.Catalog;

namespace Application.Abstractions.Persistence
{
    public interface IProductImportRepository
    {
        void Add(ProductImport productImport);
    }
}
