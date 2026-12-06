using Application.Abstractions.Persistence;
using Application.Users.Commands;
using Domain.Common;
using Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Users.Commands;

public class CreateUserCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CreateUserCommandHandler _sut;

    public CreateUserCommandHandlerTests()
    {
        _sut = new CreateUserCommandHandler(_userRepository, _unitOfWork, NullLogger<CreateUserCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ValidCommand_CreatesActiveUserInTheGivenStore()
    {
        var storeId = Guid.NewGuid();
        _userRepository.CreateAsync(Arg.Any<User>(), "StrongPass1!", Arg.Any<CancellationToken>()).Returns(Result.Success());

        var result = await _sut.Handle(
            new CreateUserCommand(storeId, Guid.NewGuid(), "João Souza", "Joao@Example.com", UserRole.Attendant, "StrongPass1!"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("joao@example.com", result.Value.Email);
        Assert.Equal(UserRole.Attendant, result.Value.Role);
        Assert.True(result.Value.IsActive);
        await _userRepository.Received(1).CreateAsync(
            Arg.Is<User>(u => u.StoreId == storeId && u.Name == "João Souza"),
            "StrongPass1!",
            Arg.Any<CancellationToken>());
        Assert.Equal(1, _unitOfWork.CommittedTransactions);
    }

    [Fact]
    public async Task Handle_EmailInUse_ReturnsTheErrorAndRollsBack()
    {
        _userRepository.CreateAsync(Arg.Any<User>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(UserErrors.EmailAlreadyInUse));

        var result = await _sut.Handle(
            new CreateUserCommand(Guid.NewGuid(), Guid.NewGuid(), "João Souza", "joao@example.com", UserRole.Attendant, "StrongPass1!"),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.EmailAlreadyInUse, result.Error);
        Assert.Equal(1, _unitOfWork.RolledBackTransactions);
    }

    [Fact]
    public async Task Handle_MissingRole_FailsWithoutCreatingTheUser()
    {
        var result = await _sut.Handle(
            new CreateUserCommand(Guid.NewGuid(), Guid.NewGuid(), "João Souza", "joao@example.com", default, "StrongPass1!"),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.RoleInvalid, result.Error);
        await _userRepository.DidNotReceive().CreateAsync(Arg.Any<User>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
