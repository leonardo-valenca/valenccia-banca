using Application.Abstractions.Persistence;
using Application.Stores.Commands;
using Domain.Stores;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Stores.Commands;

public class ChangeLowStockThresholdCommandHandlerTests
{
    private readonly IStoreRepository _storeRepository = Substitute.For<IStoreRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ChangeLowStockThresholdCommandHandler _sut;

    public ChangeLowStockThresholdCommandHandlerTests()
    {
        _sut = new ChangeLowStockThresholdCommandHandler(
            _storeRepository, _unitOfWork, NullLogger<ChangeLowStockThresholdCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ValidThreshold_ChangesAndSaves()
    {
        var store = TestUsers.Store();
        _storeRepository.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);

        var result = await _sut.Handle(new ChangeLowStockThresholdCommand(store.Id, Guid.NewGuid(), 5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, store.LowStockThreshold);
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_ThresholdOutOfRange_DoesNotSave()
    {
        var store = TestUsers.Store();
        _storeRepository.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);

        var result = await _sut.Handle(new ChangeLowStockThresholdCommand(store.Id, Guid.NewGuid(), -1), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.LowStockThresholdOutOfRange, result.Error);
        Assert.Equal(Store.DefaultLowStockThreshold, store.LowStockThreshold);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_UnknownStore_ReturnsNotFound()
    {
        _storeRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Store?)null);

        var result = await _sut.Handle(new ChangeLowStockThresholdCommand(Guid.NewGuid(), Guid.NewGuid(), 5), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.NotFound, result.Error);
    }
}
