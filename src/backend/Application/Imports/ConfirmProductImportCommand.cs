using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Domain.Stock;
using Mediator;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Imports
{
    // The client sends the file again with the mapping it confirmed; nothing was kept from the preview.
    public sealed record ConfirmProductImportCommand(Guid StoreId, Guid ActingUserId, string? FileName, byte[]? Content, ImportMapping Mapping)
        : IRequest<Result<ProductImportResultResponse>>;

    // Checks the file again inside the transaction, so a SKU or model code registered since the preview
    // is caught, and saves everything or nothing.
    public sealed class ConfirmProductImportCommandHandler(
        ICategoryRepository categoryRepository,
        IProductRepository productRepository,
        IStockRepository stockRepository,
        IProductImportRepository productImportRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        IOptions<ImportOptions> options,
        ILogger<ConfirmProductImportCommandHandler> logger) : IRequestHandler<ConfirmProductImportCommand, Result<ProductImportResultResponse>>
    {
        public async ValueTask<Result<ProductImportResultResponse>> Handle(ConfirmProductImportCommand request, CancellationToken cancellationToken)
        {
            var preparedResult = ProductImportFile.Prepare(request.FileName, request.Content, request.Mapping, options.Value);
            if (preparedResult.IsFailure)
                return Result.Failure<ProductImportResultResponse>(preparedResult.Error);

            if (preparedResult.Value.MissingFields.Count > 0)
                return Result.Failure<ProductImportResultResponse>(ImportErrors.MappingIncomplete);

            return await unitOfWork.ExecuteInTransactionAsync(
                token => ImportAsync(request, preparedResult.Value, token), cancellationToken);
        }

        private async Task<Result<ProductImportResultResponse>> ImportAsync(
            ConfirmProductImportCommand request, PreparedImport prepared, CancellationToken cancellationToken)
        {
            var plan = await ProductImportFile.PlanAsync(prepared, categoryRepository, productRepository, cancellationToken);
            if (plan.HasErrors)
                return Result.Failure<ProductImportResultResponse>(ImportErrors.HasErrors);

            var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
            var categoryIds = await CategoryIdsAsync(request.StoreId, plan, cancellationToken);

            var import = ProductImport.Record(
                request.StoreId, request.FileName!, plan.ProductCount, plan.VariantCount, plan.PieceCount, request.ActingUserId, nowUtc);

            foreach (var model in plan.Products)
            {
                var first = model.First();
                var productResult = Product.Create(request.StoreId, categoryIds[first.CategoryName!], model.Key, first.ProductName, null, first.Price!.Value);
                if (productResult.IsFailure)
                    return Result.Failure<ProductImportResultResponse>(productResult.Error);

                var product = productResult.Value;
                foreach (var line in model)
                {
                    var variantResult = product.AddVariant(line.Color, line.Size, line.Sku);
                    if (variantResult.IsFailure)
                        return Result.Failure<ProductImportResultResponse>(variantResult.Error);

                    if (line.Quantity is not > 0)
                        continue;

                    var movementResult = StockMovement.RecordImport(variantResult.Value, line.Quantity.Value, import.Id, request.ActingUserId, nowUtc);
                    if (movementResult.IsFailure)
                        return Result.Failure<ProductImportResultResponse>(movementResult.Error);

                    stockRepository.Add(movementResult.Value);
                }

                productRepository.Add(product);
            }

            productImportRepository.Add(import);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.ProductsImported(import.Id, import.ProductCount, import.VariantCount, request.ActingUserId);
            return new ProductImportResultResponse(import.Id, import.ProductCount, import.VariantCount, import.PieceCount, plan.NewCategories);
        }

        // The id of each category the products go into, creating the ones the store doesn't have yet.
        private async Task<Dictionary<string, Guid>> CategoryIdsAsync(Guid storeId, ImportPlan plan, CancellationToken cancellationToken)
        {
            var categories = await categoryRepository.ListAsync(cancellationToken);
            var ids = categories.ToDictionary(category => category.Name, category => category.Id, StringComparer.OrdinalIgnoreCase);

            foreach (var name in plan.NewCategories)
            {
                var category = Category.Create(storeId, name).Value;
                categoryRepository.Add(category);
                ids[name] = category.Id;
            }

            return ids;
        }
    }
}
