using System.Security.Claims;
using Api.Authentication;
using Application.Imports;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Api.Endpoints.Imports
{
    public static class ConfirmProductImport
    {
        public static async Task<Results<Ok<ProductImportResultResponse>, UnauthorizedHttpResult, ValidationProblem>> Handle(
            IFormFile? file,
            [FromForm] string? mapping,
            ClaimsPrincipal user,
            IMediator mediator,
            IOptions<ImportOptions> importOptions,
            IOptions<HttpJsonOptions> jsonOptions,
            CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var fileResult = await ImportUpload.ReadFileAsync(file, importOptions.Value, cancellationToken);
            if (fileResult.IsFailure)
                return ErrorResults.Validation(fileResult.Error);

            var mappingResult = ImportUpload.ReadMapping(mapping, jsonOptions);
            if (mappingResult.IsFailure)
                return ErrorResults.Validation(mappingResult.Error);

            if (mappingResult.Value is not { } confirmedMapping)
                return ErrorResults.Validation(ImportErrors.MappingIncomplete);

            var (fileName, content) = fileResult.Value;
            var command = new ConfirmProductImportCommand(session.StoreId, session.UserId, fileName, content, confirmedMapping);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
