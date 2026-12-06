using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Authentication.Commands;
using Domain.Authentication;
using Domain.Common;
using Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Authentication.Commands;

public class LoginCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IStoreRepository _storeRepository = Substitute.For<IStoreRepository>();
    private readonly IJwtTokenGenerator _jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
    private readonly ITokenHasher _tokenHasher = Substitute.For<ITokenHasher>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly LoginCommandHandler _sut;

    public LoginCommandHandlerTests()
    {
        _sut = new LoginCommandHandler(_userRepository, _storeRepository, _jwtTokenGenerator, _tokenHasher, _refreshTokenRepository, _unitOfWork, NullLogger<LoginCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_MalformedEmail_ReturnsInvalidCredentialsWithoutQueryingUsers()
    {
        var result = await _sut.Handle(new LoginCommand("not-an-email", "whatever"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidCredentials, result.Error);
        await _userRepository.DidNotReceive().VerifyCredentialsAsync(Arg.Any<Email>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RejectedCredentials_ReturnsInvalidCredentialsWithoutIssuingTokens()
    {
        _userRepository.VerifyCredentialsAsync(Arg.Any<Email>(), "wrong", Arg.Any<CancellationToken>())
            .Returns(Result.Failure<User>(UserErrors.InvalidCredentials));

        var result = await _sut.Handle(new LoginCommand("user@example.com", "wrong"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidCredentials, result.Error);
        _refreshTokenRepository.DidNotReceive().Add(Arg.Any<RefreshToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ValidCredentials_IssuesTokensAndReturnsTheSession()
    {
        var store = TestUsers.Store("Loja Centro");
        var user = TestUsers.InStore(store, UserRole.Administrator);
        _userRepository.VerifyCredentialsAsync(Arg.Any<Email>(), "correct", Arg.Any<CancellationToken>())
            .Returns(Result.Success(user));
        _storeRepository.GetByIdAsync(store.Id, Arg.Any<CancellationToken>()).Returns(store);
        _jwtTokenGenerator.Generate(user).Returns(new AccessToken("jwt-value", DateTime.UtcNow.AddMinutes(15)));
        _tokenHasher.Hash(Arg.Any<string>()).Returns("hashed-refresh-token");

        var result = await _sut.Handle(new LoginCommand("user@example.com", "correct"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("jwt-value", result.Value.AccessToken);
        Assert.Equal(user.Id, result.Value.User.Id);
        Assert.Equal(UserRole.Administrator, result.Value.User.Role);
        Assert.Equal("Loja Centro", result.Value.User.StoreName);
        Assert.NotEqual("hashed-refresh-token", result.Value.RefreshToken);
        _refreshTokenRepository.Received(1).Add(Arg.Is<RefreshToken>(rt => rt.TokenHash == "hashed-refresh-token" && rt.UserId == user.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
