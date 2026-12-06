using Application.Abstractions.Persistence;
using Application.Products.Commands;
using Domain.Catalog;
using NSubstitute;

namespace Application.Tests.Products.Commands;

public class UpdateProductCommandHandlerTests
{
    private static readonly Guid StoreId = Guid.NewGuid();

    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly UpdateProductCommandHandler _sut;

    private readonly Category _currentCategory = Category.Create(StoreId, "Camisetas").Value;
    private readonly Category _otherCategory = Category.Create(StoreId, "Blusas").Value;
    private readonly Product _product;

    public UpdateProductCommandHandlerTests()
    {
        _sut = new UpdateProductCommandHandler(_productRepository, _categoryRepository, _unitOfWork);
        _product = Product.Create(StoreId, _currentCategory.Id, "CAM001", "Camiseta", null, 50m).Value;

        _productRepository.GetByIdAsync(_product.Id, Arg.Any<CancellationToken>()).Returns(_product);
        _categoryRepository.GetByIdAsync(_currentCategory.Id, Arg.Any<CancellationToken>()).Returns(_currentCategory);
        _categoryRepository.GetByIdAsync(_otherCategory.Id, Arg.Any<CancellationToken>()).Returns(_otherCategory);
    }

    [Fact]
    public async Task Handle_CategoryInactivatedAfterwards_StillAllowsEditingTheProduct()
    {
        _currentCategory.SetActive(false);

        var result = await _sut.Handle(new UpdateProductCommand(_product.Id, _currentCategory.Id, "Camiseta Gola V", null, 60m), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Camiseta Gola V", _product.Name);
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_MovingToAnInactiveCategory_FailsWithoutSaving()
    {
        _otherCategory.SetActive(false);

        var result = await _sut.Handle(new UpdateProductCommand(_product.Id, _otherCategory.Id, "Camiseta", null, 50m), CancellationToken.None);

        Assert.Equal(CategoryErrors.Inactive, result.Error);
        Assert.Equal(_currentCategory.Id, _product.CategoryId);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_UnknownProduct_FailsWithNotFound()
    {
        var result = await _sut.Handle(new UpdateProductCommand(Guid.NewGuid(), _currentCategory.Id, "Camiseta", null, 50m), CancellationToken.None);

        Assert.Equal(ProductErrors.NotFound, result.Error);
    }
}
