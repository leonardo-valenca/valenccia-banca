using Application.Abstractions.Persistence;
using Application.Stock.Commands;
using Domain.Catalog;
using Domain.Stock;
using NSubstitute;

namespace Application.Tests.Stock.Commands;

public class StockCommandHandlerTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly IStockRepository _stockRepository = Substitute.For<IStockRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ManualTimeProvider _timeProvider = new();
    private readonly Product _product = Product.Create(Guid.NewGuid(), Guid.NewGuid(), "CAM001", "Camiseta Básica", null, 79.90m).Value;
    private readonly ProductVariant _variant;

    public StockCommandHandlerTests()
    {
        _variant = _product.AddVariant("Preto", "M", "CAMBAS-PRE-M").Value;
        _stockRepository.GetVariantForChangeAsync(_variant.Id, Arg.Any<CancellationToken>())
            .Returns(_ => new VariantForStockChange(_variant, _product));
    }

    private RecordStockEntryCommandHandler EntryHandler() => new(_stockRepository, _unitOfWork, _timeProvider);

    private RecordStockAdjustmentCommandHandler AdjustmentHandler() => new(_stockRepository, _unitOfWork, _timeProvider);

    [Fact]
    public async Task Entry_SavesTheMovementInsideATransactionAndAnswersTheNewBalance()
    {
        var result = await EntryHandler().Handle(new RecordStockEntryCommand(_variant.Id, 6, UserId), CancellationToken.None);

        Assert.Equal(6, result.Value.StockQuantity);
        _stockRepository.Received(1).Add(Arg.Is<StockMovement>(m => m.Id == result.Value.MovementId && m.CreatedByUserId == UserId));
        Assert.Equal((1, 1), (_unitOfWork.SaveChangesCalls, _unitOfWork.CommittedTransactions));
    }

    [Fact]
    public async Task Entry_UnknownVariant_IsNotFound()
    {
        var result = await EntryHandler().Handle(new RecordStockEntryCommand(Guid.NewGuid(), 6, UserId), CancellationToken.None);

        Assert.Equal(ProductErrors.VariantNotFound, result.Error);
        Assert.Equal((0, 1), (_unitOfWork.SaveChangesCalls, _unitOfWork.RolledBackTransactions));
    }

    [Fact]
    public async Task Entry_InactiveVariant_IsRefused()
    {
        _product.SetVariantActive(_variant.Id, false);

        var result = await EntryHandler().Handle(new RecordStockEntryCommand(_variant.Id, 6, UserId), CancellationToken.None);

        Assert.Equal(StockErrors.EntryForInactiveItem, result.Error);
        Assert.Equal(0, _variant.StockQuantity);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Entry_InactiveProduct_IsRefused()
    {
        _product.SetActive(false);

        var result = await EntryHandler().Handle(new RecordStockEntryCommand(_variant.Id, 6, UserId), CancellationToken.None);

        Assert.Equal(StockErrors.EntryForInactiveItem, result.Error);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Adjustment_OfAnInactiveVariant_IsAllowedSoLeftoversCanBeWrittenOff()
    {
        await EntryHandler().Handle(new RecordStockEntryCommand(_variant.Id, 2, UserId), CancellationToken.None);
        _product.SetVariantActive(_variant.Id, false);

        var result = await AdjustmentHandler().Handle(
            new RecordStockAdjustmentCommand(_variant.Id, -2, "Peças descartadas", UserId), CancellationToken.None);

        Assert.Equal(0, result.Value.StockQuantity);
    }

    [Fact]
    public async Task Adjustment_BelowZero_RollsBackWithoutSaving()
    {
        var result = await AdjustmentHandler().Handle(
            new RecordStockAdjustmentCommand(_variant.Id, -1, "Contagem", UserId), CancellationToken.None);

        Assert.Equal("Stock.NotEnoughStock", result.Error.Code);
        _stockRepository.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.Equal((0, 1), (_unitOfWork.SaveChangesCalls, _unitOfWork.RolledBackTransactions));
    }
}
