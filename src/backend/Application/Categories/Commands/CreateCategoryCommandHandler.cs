using Application.Abstractions.Persistence;
using Application.Categories.Responses;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Categories.Commands
{
    public sealed class CreateCategoryCommandHandler(ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
        : IRequestHandler<CreateCategoryCommand, Result<CategoryResponse>>
    {
        public async ValueTask<Result<CategoryResponse>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
        {
            var categoryResult = Category.Create(request.StoreId, request.Name);
            if (categoryResult.IsFailure)
                return Result.Failure<CategoryResponse>(categoryResult.Error);

            var category = categoryResult.Value;

            if (await categoryRepository.NameExistsAsync(category.Name, exceptCategoryId: null, cancellationToken))
                return Result.Failure<CategoryResponse>(CategoryErrors.NameAlreadyInUse);

            categoryRepository.Add(category);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return CategoryResponse.From(category);
        }
    }
}
