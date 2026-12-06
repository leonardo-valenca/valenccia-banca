using Domain.Common;
using Mediator;

namespace Application.Categories.Commands
{
    public sealed record SetCategoryActiveCommand(Guid CategoryId, bool IsActive) : IRequest<Result>;
}
