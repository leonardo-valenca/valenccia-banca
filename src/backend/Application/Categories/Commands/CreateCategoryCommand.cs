using Application.Categories.Responses;
using Domain.Common;
using Mediator;

namespace Application.Categories.Commands
{
    public sealed record CreateCategoryCommand(Guid StoreId, string Name) : IRequest<Result<CategoryResponse>>;
}
