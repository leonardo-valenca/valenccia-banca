using Application.Abstractions.Persistence;
using Domain.Common;
using Mediator;
using Microsoft.Extensions.Options;

namespace Application.Imports
{
    // Without a mapping, the columns are matched by their headers. Nothing is saved.
    public sealed record PreviewProductImportQuery(string? FileName, byte[]? Content, ImportMapping? Mapping)
        : IRequest<Result<ProductImportPreviewResponse>>;

    public sealed class PreviewProductImportQueryHandler(
        ICategoryRepository categoryRepository,
        IProductRepository productRepository,
        IOptions<ImportOptions> options) : IRequestHandler<PreviewProductImportQuery, Result<ProductImportPreviewResponse>>
    {
        public async ValueTask<Result<ProductImportPreviewResponse>> Handle(PreviewProductImportQuery request, CancellationToken cancellationToken)
        {
            var preparedResult = ProductImportFile.Prepare(request.FileName, request.Content, request.Mapping, options.Value);
            if (preparedResult.IsFailure)
                return Result.Failure<ProductImportPreviewResponse>(preparedResult.Error);

            var prepared = preparedResult.Value;
            var plan = prepared.MissingFields.Count == 0
                ? await ProductImportFile.PlanAsync(prepared, categoryRepository, productRepository, cancellationToken)
                : null;

            return new ProductImportPreviewResponse(
                request.FileName!,
                prepared.Table.EncodingName,
                prepared.Table.Delimiter.ToString(),
                prepared.Table.Headers,
                prepared.VariationColumns.Count > 0,
                prepared.Mapping,
                prepared.MissingFields,
                plan?.Lines.Select(ImportLineResponse.From).ToList() ?? [],
                plan is null ? null : ImportSummaryResponse.From(plan));
        }
    }
}
