using Application.Abstractions.Persistence;
using Application.Users.Commands;
using Domain.Authentication;
using Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Users.Commands;

public class SetUserActiveCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly SetUserActiveCommandHandler _sut;

    public SetUserActiveCommandHandlerTests()
    {
        _sut = new SetUserActiveCommandHandler(_userRepository, _refreshTokenRepository, _unitOfWork, NullLogger<SetUserActiveCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_AdministratorDeactivatingThemselves_IsRejected()
    {
        var administratorId = Guid.NewGuid();

        var result = await _sut.Handle(new SetUserActiveCommand(Guid.NewGuid(), administratorId, administratorId, IsActive: false), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.CannotDeactivateSelf, result.Error);
        await _userRepository.DidNotReceive().SetActiveAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UserOutsideTheStore_ReturnsNotFound()
    {
        var storeId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _userRepository.GetInStoreAsync(userId, storeId, Arg.Any<CancellationToken>()).Returns((User?)null);

        var result = await _sut.Handle(new SetUserActiveCommand(storeId, Guid.NewGuid(), userId, IsActive: false), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
        await _userRepository.DidNotReceive().SetActiveAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Deactivate_DeactivatesAndRevokesSessionsInOneTransaction()
    {
        var store = TestUsers.Store();
        var user = TestUsers.InStore(store);
        var activeToken = RefreshToken.Create(user.Id, "hash", TimeSpan.FromDays(30));
        _userRepository.GetInStoreAsync(user.Id, store.Id, Arg.Any<CancellationToken>()).Returns(user);
        _refreshTokenRepository.GetActiveByUserIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns([activeToken]);

        var result = await _sut.Handle(new SetUserActiveCommand(store.Id, Guid.NewGuid(), user.Id, IsActive: false), CancellationToken.None);

        Assert.True(result.IsSuccess);
        await _userRepository.Received(1).SetActiveAsync(user.Id, false, Arg.Any<CancellationToken>());
        Assert.True(activeToken.IsRevoked);
        Assert.Equal(1, _unitOfWork.CommittedTransactions);
    }

    [Fact]
    public async Task Handle_ActivateInactiveUser_ActivatesWithoutTouchingSessions()
    {
        var store = TestUsers.Store();
        var user = TestUsers.InStore(store, isActive: false);
        _userRepository.GetInStoreAsync(user.Id, store.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _sut.Handle(new SetUserActiveCommand(store.Id, Guid.NewGuid(), user.Id, IsActive: true), CancellationToken.None);

        Assert.True(result.IsSuccess);
        await _userRepository.Received(1).SetActiveAsync(user.Id, true, Arg.Any<CancellationToken>());
        await _refreshTokenRepository.DidNotReceive().GetActiveByUserIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UserAlreadyInRequestedState_ChangesNothing()
    {
        var store = TestUsers.Store();
        var user = TestUsers.InStore(store, isActive: true);
        _userRepository.GetInStoreAsync(user.Id, store.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _sut.Handle(new SetUserActiveCommand(store.Id, Guid.NewGuid(), user.Id, IsActive: true), CancellationToken.None);

        Assert.True(result.IsSuccess);
        await _userRepository.DidNotReceive().SetActiveAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }
}
