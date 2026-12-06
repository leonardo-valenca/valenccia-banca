using Application.Imports;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Api.Endpoints.Imports
{
    public static class PreviewProductImport
    {
        // The mapping is optional: without it the columns are matched by their headers.
        public static async Task<Results<Ok<ProductImportPreviewResponse>, ValidationProblem>> Handle(
            IFormFile? file,
            [FromForm] string? mapping,
            IMediator mediator,
            IOptions<ImportOptions> importOptions,
            IOptions<HttpJsonOptions> jsonOptions,
            CancellationToken cancellationToken)
        {
            var fileResult = await ImportUpload.ReadFileAsync(file, importOptions.Value, cancellationToken);
            if (fileResult.IsFailure)
                return ErrorResults.Validation(fileResult.Error);

            var mappingResult = ImportUpload.ReadMapping(mapping, jsonOptions);
            if (mappingResult.IsFailure)
                return ErrorResults.Validation(mappingResult.Error);

            var (fileName, content) = fileResult.Value;
            var result = await mediator.Send(new PreviewProductImportQuery(fileName, content, mappingResult.Value), cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
