using Application.Categories.Responses;
using Domain.Common;
using Mediator;

namespace Application.Categories.Queries
{
    public sealed record GetCategoriesQuery : IRequest<Result<IReadOnlyList<CategoryResponse>>>;
}
