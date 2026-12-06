using Application.Abstractions.Persistence;
using Application.Stores.Commands;
using Domain.Common;
using Domain.Stores;
using Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Stores.Commands;

public class ProvisionStoreCommandHandlerTests
{
    private readonly IStoreRepository _storeRepository = Substitute.For<IStoreRepository>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ProvisionStoreCommandHandler _sut;

    public ProvisionStoreCommandHandlerTests()
    {
        _sut = new ProvisionStoreCommandHandler(_storeRepository, _userRepository, _unitOfWork, NullLogger<ProvisionStoreCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ValidCommand_CreatesStoreAndItsAdministratorInOneTransaction()
    {
        _userRepository.CreateAsync(Arg.Any<User>(), "StrongPass1!", Arg.Any<CancellationToken>()).Returns(Result.Success());

        var result = await _sut.Handle(new ProvisionStoreCommand("Loja Centro", "Maria Silva", "maria@example.com", "StrongPass1!"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _storeRepository.Received(1).Add(Arg.Is<Store>(s => s.Id == result.Value.StoreId && s.Name == "Loja Centro"));
        await _userRepository.Received(1).CreateAsync(
            Arg.Is<User>(u => u.Id == result.Value.AdministratorId && u.StoreId == result.Value.StoreId && u.Role == UserRole.Administrator),
            "StrongPass1!",
            Arg.Any<CancellationToken>());
        Assert.Equal(1, _unitOfWork.CommittedTransactions);
    }

    [Fact]
    public async Task Handle_AdministratorRejected_RollsBackTheStore()
    {
        _userRepository.CreateAsync(Arg.Any<User>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(UserErrors.EmailAlreadyInUse));

        var result = await _sut.Handle(new ProvisionStoreCommand("Loja Centro", "Maria Silva", "maria@example.com", "StrongPass1!"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.EmailAlreadyInUse, result.Error);
        Assert.Equal(1, _unitOfWork.RolledBackTransactions);
        Assert.Equal(0, _unitOfWork.CommittedTransactions);
    }

    [Fact]
    public async Task Handle_InvalidStoreName_FailsWithoutTouchingTheDatabase()
    {
        var result = await _sut.Handle(new ProvisionStoreCommand(" ", "Maria Silva", "maria@example.com", "StrongPass1!"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.NameEmpty, result.Error);
        _storeRepository.DidNotReceive().Add(Arg.Any<Store>());
        Assert.Equal(0, _unitOfWork.SaveChangesCalls);
    }
}
