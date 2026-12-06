using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Domain.Stock;

namespace Application.Products.Commands
{
    // Checks that need the database, shared by the product commands.
    internal static class ProductRules
    {
        // Far more than any real clash of generated SKUs needs. It only bounds the queries of one request.
        private const int MaxSkuGenerationRounds = 20;

        // A category a product is being moved to must exist in the store and be active.
        public static async Task<Result> EnsureCategoryCanBeChosenAsync(
            ICategoryRepository categoryRepository, Guid categoryId, CancellationToken cancellationToken)
        {
            var category = await categoryRepository.GetByIdAsync(categoryId, cancellationToken);
            if (category is null)
                return Result.Failure(CategoryErrors.NotFound);

            if (!category.IsActive)
                return Result.Failure(CategoryErrors.Inactive);

            return Result.Success();
        }

        // All or nothing: the first invalid variant stops the batch, and nothing is saved by the caller.
        // Returns the entries for the initial stock, which the caller saves with the product.
        public static async Task<Result<IReadOnlyList<StockMovement>>> AddVariantsAsync(
            Product product,
            IReadOnlyList<NewVariant> variants,
            Guid actingUserId,
            DateTime nowUtc,
            IProductRepository productRepository,
            CancellationToken cancellationToken)
        {
            var skusResult = await FillMissingSkusAsync(product, variants, productRepository, cancellationToken);
            if (skusResult.IsFailure)
                return Result.Failure<IReadOnlyList<StockMovement>>(skusResult.Error);

            var newSkus = new List<string>(variants.Count);
            var initialEntries = new List<StockMovement>();

            for (var index = 0; index < variants.Count; index++)
            {
                var variant = variants[index];

                var addResult = product.AddVariant(variant.Color, variant.Size, skusResult.Value[index]);
                if (addResult.IsFailure)
                    return Result.Failure<IReadOnlyList<StockMovement>>(addResult.Error);

                newSkus.Add(addResult.Value.Sku);

                if (variant.InitialStock == 0)
                    continue;

                var entryResult = StockMovement.RecordEntry(addResult.Value, variant.InitialStock, actingUserId, nowUtc);
                if (entryResult.IsFailure)
                    return Result.Failure<IReadOnlyList<StockMovement>>(entryResult.Error);

                initialEntries.Add(entryResult.Value);
            }

            if (newSkus.Count > 0)
            {
                var skusInUse = await productRepository.FindSkusInUseAsync(newSkus, cancellationToken);
                if (skusInUse.Count > 0)
                    return Result.Failure<IReadOnlyList<StockMovement>>(ProductErrors.SkuAlreadyInUse(skusInUse[0]));
            }

            return Result.Success<IReadOnlyList<StockMovement>>(initialEntries);
        }

        // The SKU of each variant, in the same order: the one sent, or a generated one that neither
        // the store nor this request uses yet. SKUs that were sent are validated later, by the product.
        private static async Task<Result<string?[]>> FillMissingSkusAsync(
            Product product, IReadOnlyList<NewVariant> variants, IProductRepository productRepository, CancellationToken cancellationToken)
        {
            var skus = variants.Select(variant => string.IsNullOrWhiteSpace(variant.Sku) ? null : variant.Sku).ToArray();

            var taken = product.Variants.Select(variant => variant.Sku).ToHashSet();
            foreach (var sku in skus.OfType<string>())
                taken.Add(sku.Trim().ToUpperInvariant());

            var pending = new List<PendingSku>();
            for (var index = 0; index < variants.Count; index++)
            {
                if (skus[index] is not null)
                    continue;

                var colorResult = ProductVariant.NormalizeColor(variants[index].Color);
                if (colorResult.IsFailure)
                    return Result.Failure<string?[]>(colorResult.Error);

                var sizeResult = ProductVariant.NormalizeSize(variants[index].Size);
                if (sizeResult.IsFailure)
                    return Result.Failure<string?[]>(sizeResult.Error);

                pending.Add(new PendingSku(index, colorResult.Value, sizeResult.Value, SkuSuggestion.For(product.ModelCode, colorResult.Value, sizeResult.Value)));
            }

            // Each round asks the store once about every candidate. Those in use try their next number.
            for (var round = 0; pending.Count > 0 && round < MaxSkuGenerationRounds; round++)
            {
                foreach (var item in pending)
                {
                    while (!taken.Add(item.Candidate))
                        item.Number++;
                }

                var inUse = await productRepository.FindSkusInUseAsync(pending.Select(item => item.Candidate).ToList(), cancellationToken);

                foreach (var item in pending.ToList())
                {
                    if (inUse.Contains(item.Candidate))
                    {
                        item.Number++;
                        continue;
                    }

                    skus[item.Index] = item.Candidate;
                    pending.Remove(item);
                }
            }

            if (pending.Count > 0)
                return Result.Failure<string?[]>(ProductErrors.SkuNotGenerated(pending[0].Color, pending[0].Size));

            return skus;
        }

        private sealed class PendingSku(int index, string color, string size, string suggestion)
        {
            public int Index { get; } = index;

            public string Color { get; } = color;

            public string Size { get; } = size;

            public int Number { get; set; } = 1;

            public string Candidate => SkuSuggestion.Numbered(suggestion, Number);
        }
    }
}
