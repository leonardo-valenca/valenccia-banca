using Domain.Common;

namespace Domain.Catalog
{
    public sealed class Category : IStoreOwned
    {
        public const int NameMaxLength = 60;

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public string Name { get; private set; } = null!;

        public bool IsActive { get; private set; }

        private Category() { }

        public static Result<Category> Create(Guid storeId, string? name)
        {
            var nameResult = ValidateName(name);
            if (nameResult.IsFailure)
                return Result.Failure<Category>(nameResult.Error);

            return new Category
            {
                Id = Guid.NewGuid(),
                StoreId = storeId,
                Name = nameResult.Value,
                IsActive = true
            };
        }

        public Result Rename(string? name)
        {
            var nameResult = ValidateName(name);
            if (nameResult.IsFailure)
                return nameResult;

            Name = nameResult.Value;
            return Result.Success();
        }

        // An inactive category is no longer offered for products, but the products already in it keep it.
        public void SetActive(bool isActive) => IsActive = isActive;

        private static Result<string> ValidateName(string? name)
        {
            var collapsed = CatalogText.Collapse(name);

            if (collapsed.Length == 0)
                return Result.Failure<string>(CategoryErrors.NameEmpty);

            if (collapsed.Length > NameMaxLength)
                return Result.Failure<string>(CategoryErrors.NameTooLong);

            return collapsed;
        }
    }
}
