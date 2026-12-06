using Domain.Common;
using Mediator;

namespace Application.Categories.Commands
{
    public sealed record RenameCategoryCommand(Guid CategoryId, string Name) : IRequest<Result>;
}
