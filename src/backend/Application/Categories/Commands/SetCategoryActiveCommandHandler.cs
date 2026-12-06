using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Categories.Commands
{
    public sealed class SetCategoryActiveCommandHandler(ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
        : IRequestHandler<SetCategoryActiveCommand, Result>
    {
        public async ValueTask<Result> Handle(SetCategoryActiveCommand request, CancellationToken cancellationToken)
        {
            var category = await categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
            if (category is null)
                return Result.Failure(CategoryErrors.NotFound);

            category.SetActive(request.IsActive);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }
}
