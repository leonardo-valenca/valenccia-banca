using Application.Abstractions.Persistence;
using Application.Products.Commands;
using Domain.Catalog;
using Domain.Stock;
using NSubstitute;

namespace Application.Tests.Products.Commands;

public class CreateProductCommandHandlerTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IStockRepository _stockRepository = Substitute.For<IStockRepository>();
    private readonly ManualTimeProvider _timeProvider = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CreateProductCommandHandler _sut;
    private readonly Category _category = Category.Create(StoreId, "Camisetas").Value;

    public CreateProductCommandHandlerTests()
    {
        _sut = new CreateProductCommandHandler(_productRepository, _categoryRepository, _stockRepository, _unitOfWork, _timeProvider);
        _categoryRepository.GetByIdAsync(_category.Id, Arg.Any<CancellationToken>()).Returns(_category);
        _productRepository.FindSkusInUseAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns([]);
    }

    private CreateProductCommand Command(Guid? categoryId = null, params NewVariant[] variants) =>
        new(StoreId, UserId, categoryId ?? _category.Id, "bl001", "Camiseta Básica", null, 79.90m, variants);

    [Fact]
    public async Task Handle_GridOfColorsAndSizes_SavesTheProductWithVariantsInSizeOrder()
    {
        var result = await _sut.Handle(Command(null,
            new NewVariant("Preto", "G", "CAMBAS-PRE-G"),
            new NewVariant("Preto", "P", "CAMBAS-PRE-P"),
            new NewVariant("Preto", "M", "CAMBAS-PRE-M")), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("BL001", result.Value.ModelCode);
        Assert.Equal(["P", "M", "G"], result.Value.Variants.Select(v => v.Size));
        _productRepository.Received(1).Add(Arg.Is<Product>(p => p.Variants.Count == 3 && p.StoreId == StoreId));
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_ModelCodeUsedByAnotherProduct_FailsWithoutSaving()
    {
        _productRepository.ModelCodeExistsAsync("BL001", Arg.Any<CancellationToken>()).Returns(true);

        var result = await _sut.Handle(Command(null, new NewVariant("Preto", "M", "BL001-PRE-M")), CancellationToken.None);

        Assert.Equal(ProductErrors.ModelCodeAlreadyInUse("BL001"), result.Error);
        _productRepository.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_VariantsWithoutSku_GetOneFromTheModelCodeColorAndSize()
    {
        var result = await _sut.Handle(Command(null,
            new NewVariant("Preto", "M"),
            new NewVariant("Azul marinho", "GG", "  "),
            new NewVariant("Branco", "M", "meu-sku")), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            ["Azul marinho BL001-AZM-GG", "Branco MEU-SKU", "Preto BL001-PRE-M"],
            result.Value.Variants.Select(v => $"{v.Color} {v.Sku}"));
    }

    // Verde and Vermelho shorten to the same code, a typed SKU already has the first counter, and
    // another product of the store uses the plain SKU of the last variant.
    [Fact]
    public async Task Handle_GeneratedSkusThatClash_GetACounter()
    {
        _productRepository.FindSkusInUseAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyCollection<string>>().Where(sku => sku == "BL001-AZU-M").ToList());

        var result = await _sut.Handle(Command(null,
            new NewVariant("Verde", "M"),
            new NewVariant("Vermelho", "M"),
            new NewVariant("Vinho", "M", "BL001-VER-M-2"),
            new NewVariant("Azul", "M")), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            ["Azul BL001-AZU-M-2", "Verde BL001-VER-M", "Vermelho BL001-VER-M-3", "Vinho BL001-VER-M-2"],
            result.Value.Variants.Select(v => $"{v.Color} {v.Sku}"));
    }

    [Fact]
    public async Task Handle_VariantWithoutSkuAndWithoutColor_FailsWithTheColorError()
    {
        var result = await _sut.Handle(Command(null, new NewVariant(" ", "M")), CancellationToken.None);

        Assert.Equal(ProductErrors.ColorEmpty, result.Error);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_CategoryNotInTheStore_FailsWithoutSaving()
    {
        var result = await _sut.Handle(Command(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(CategoryErrors.NotFound, result.Error);
        _productRepository.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_InactiveCategory_FailsWithoutSaving()
    {
        _category.SetActive(false);

        var result = await _sut.Handle(Command(), CancellationToken.None);

        Assert.Equal(CategoryErrors.Inactive, result.Error);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_SkuUsedByAnotherProduct_FailsWithoutSaving()
    {
        _productRepository.FindSkusInUseAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(["CAMBAS-PRE-M"]);

        var result = await _sut.Handle(Command(null, new NewVariant("Preto", "M", "cambas-pre-m")), CancellationToken.None);

        Assert.Equal(ProductErrors.SkuAlreadyInUse("CAMBAS-PRE-M"), result.Error);
        _productRepository.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_InvalidVariant_FailsWithoutCheckingSkusOrSaving()
    {
        var result = await _sut.Handle(Command(null,
            new NewVariant("Preto", "M", "SKU-1"),
            new NewVariant("Preto", "M", "SKU-2")), CancellationToken.None);

        Assert.Equal("Product.VariantDuplicated", result.Error.Code);
        await _productRepository.DidNotReceiveWithAnyArgs().FindSkusInUseAsync(default!, default);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_InitialStock_IsSavedAsAnEntryByTheActingUser()
    {
        var result = await _sut.Handle(Command(null,
            new NewVariant("Preto", "P", "CAMBAS-PRE-P", InitialStock: 4),
            new NewVariant("Preto", "M", "CAMBAS-PRE-M")), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([4, 0], result.Value.Variants.Select(v => v.StockQuantity));

        var withStock = result.Value.Variants.Single(v => v.Sku == "CAMBAS-PRE-P");
        _stockRepository.Received(1).Add(Arg.Any<StockMovement>());
        _stockRepository.Received(1).Add(Arg.Is<StockMovement>(m =>
            m.VariantId == withStock.Id &&
            m.Type == StockMovementType.Entry &&
            m.Quantity == 4 &&
            m.BalanceAfter == 4 &&
            m.CreatedByUserId == UserId &&
            m.CreatedAtUtc == _timeProvider.GetUtcNow().UtcDateTime));
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_NegativeInitialStock_FailsWithoutSaving()
    {
        var result = await _sut.Handle(Command(null, new NewVariant("Preto", "M", "CAMBAS-PRE-M", InitialStock: -1)), CancellationToken.None);

        Assert.Equal(StockErrors.EntryQuantityInvalid, result.Error);
        _productRepository.DidNotReceiveWithAnyArgs().Add(default!);
        _stockRepository.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }
}
