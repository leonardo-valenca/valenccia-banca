using Application.Abstractions.Persistence;
using Application.Stores.Commands;
using Domain.Stores;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Stores.Commands;

public class RenameStoreCommandHandlerTests
{
    private readonly IStoreRepository _storeRepository = Substitute.For<IStoreRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly RenameStoreCommandHandler _sut;

    public RenameStoreCommandHandlerTests()
    {
        _sut = new RenameStoreCommandHandler(_storeRepository, _unitOfWork, NullLogger<RenameStoreCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ValidName_RenamesAndSaves()
    {
        var store = TestUsers.Store("Loja Centro");
        _storeRepository.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);

        var result = await _sut.Handle(new RenameStoreCommand(store.Id, Guid.NewGuid(), "Loja Bairro"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Loja Bairro", store.Name);
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_InvalidName_DoesNotSave()
    {
        var store = TestUsers.Store("Loja Centro");
        _storeRepository.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);

        var result = await _sut.Handle(new RenameStoreCommand(store.Id, Guid.NewGuid(), ""), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.NameEmpty, result.Error);
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Handle_UnknownStore_ReturnsNotFound()
    {
        _storeRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Store?)null);

        var result = await _sut.Handle(new RenameStoreCommand(Guid.NewGuid(), Guid.NewGuid(), "Loja Bairro"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.NotFound, result.Error);
    }
}
