using Application.Abstractions.Persistence;
using Application.Authentication.Queries;
using Domain.Users;
using NSubstitute;

namespace Application.Tests.Authentication.Queries;

public class GetCurrentUserQueryHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IStoreRepository _storeRepository = Substitute.For<IStoreRepository>();
    private readonly GetCurrentUserQueryHandler _sut;

    public GetCurrentUserQueryHandlerTests()
    {
        _sut = new GetCurrentUserQueryHandler(_userRepository, _storeRepository);
    }

    [Fact]
    public async Task Handle_ActiveUser_ReturnsUserWithCurrentStoreName()
    {
        var store = TestUsers.Store("Loja Centro");
        var user = TestUsers.InStore(store, UserRole.Attendant);
        _userRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _storeRepository.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);

        var result = await _sut.Handle(new GetCurrentUserQuery(user.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Name, result.Value.Name);
        Assert.Equal(UserRole.Attendant, result.Value.Role);
        Assert.Equal("Loja Centro", result.Value.StoreName);
    }

    [Fact]
    public async Task Handle_InactiveUser_ReturnsNotFound()
    {
        var user = TestUsers.InStore(TestUsers.Store(), isActive: false);
        _userRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _sut.Handle(new GetCurrentUserQuery(user.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Handle_UnknownUser_ReturnsNotFound()
    {
        _userRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var result = await _sut.Handle(new GetCurrentUserQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
    }
}
