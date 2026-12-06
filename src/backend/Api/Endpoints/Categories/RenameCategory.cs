using Application.Categories.Commands;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Categories
{
    public static class RenameCategory
    {
        public sealed record Request(string Name);

        public static async Task<Results<NoContent, NotFound, ValidationProblem>> Handle(
            Guid id, Request request, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RenameCategoryCommand(id, request.Name), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            // Also the answer for a category of another store, which must look the same as one that doesn't exist.
            if (result.Error == CategoryErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
