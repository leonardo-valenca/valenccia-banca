using Application.Categories.Queries;
using Application.Categories.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Categories
{
    public static class ListCategories
    {
        public static async Task<Ok<IReadOnlyList<CategoryResponse>>> Handle(IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetCategoriesQuery(), cancellationToken);
            return TypedResults.Ok(result.Value);
        }
    }
}
