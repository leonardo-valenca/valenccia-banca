using Application.Abstractions.Persistence;
using Application.Categories.Commands;
using Domain.Catalog;
using NSubstitute;

namespace Application.Tests.Categories.Commands;

public class CategoryCommandHandlerTests
{
    private static readonly Guid StoreId = Guid.NewGuid();

    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Create_NameAlreadyUsedInTheStore_FailsWithoutSaving()
    {
        _categoryRepository.NameExistsAsync("Camisetas", null, Arg.Any<CancellationToken>()).Returns(true);
        var sut = new CreateCategoryCommandHandler(_categoryRepository, _unitOfWork);

        var result = await sut.Handle(new CreateCategoryCommand(StoreId, "  Camisetas "), CancellationToken.None);

        Assert.Equal(CategoryErrors.NameAlreadyInUse, result.Error);
        _categoryRepository.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Rename_ToTheNameOfAnotherCategory_FailsWithoutSaving()
    {
        var category = Category.Create(StoreId, "Blusas").Value;
        _categoryRepository.GetByIdAsync(category.Id, Arg.Any<CancellationToken>()).Returns(category);
        _categoryRepository.NameExistsAsync("Camisetas", category.Id, Arg.Any<CancellationToken>()).Returns(true);
        var sut = new RenameCategoryCommandHandler(_categoryRepository, _unitOfWork);

        var result = await sut.Handle(new RenameCategoryCommand(category.Id, "Camisetas"), CancellationToken.None);

        Assert.Equal(CategoryErrors.NameAlreadyInUse, result.Error);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }
}
