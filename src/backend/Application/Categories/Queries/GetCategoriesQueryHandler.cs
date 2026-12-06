using Application.Abstractions.Persistence;
using Application.Categories.Responses;
using Domain.Common;
using Mediator;

namespace Application.Categories.Queries
{
    public sealed class GetCategoriesQueryHandler(ICategoryRepository categoryRepository)
        : IRequestHandler<GetCategoriesQuery, Result<IReadOnlyList<CategoryResponse>>>
    {
        public async ValueTask<Result<IReadOnlyList<CategoryResponse>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
        {
            var categories = await categoryRepository.ListAsync(cancellationToken);
            return Result.Success<IReadOnlyList<CategoryResponse>>(categories.Select(CategoryResponse.From).ToList());
        }
    }
}
