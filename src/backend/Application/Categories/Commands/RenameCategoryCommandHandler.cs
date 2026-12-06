using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Categories.Commands
{
    public sealed class RenameCategoryCommandHandler(ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
        : IRequestHandler<RenameCategoryCommand, Result>
    {
        public async ValueTask<Result> Handle(RenameCategoryCommand request, CancellationToken cancellationToken)
        {
            var category = await categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
            if (category is null)
                return Result.Failure(CategoryErrors.NotFound);

            var renameResult = category.Rename(request.Name);
            if (renameResult.IsFailure)
                return renameResult;

            if (await categoryRepository.NameExistsAsync(category.Name, category.Id, cancellationToken))
                return Result.Failure(CategoryErrors.NameAlreadyInUse);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }
}
