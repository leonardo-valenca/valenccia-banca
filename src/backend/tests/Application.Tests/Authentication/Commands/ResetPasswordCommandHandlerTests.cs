using Application.Abstractions.Persistence;
using Application.Authentication.Commands;
using Domain.Authentication;
using Domain.Common;
using Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Authentication.Commands;

public class ResetPasswordCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ResetPasswordCommandHandler _sut;

    public ResetPasswordCommandHandlerTests()
    {
        _sut = new ResetPasswordCommandHandler(_userRepository, _refreshTokenRepository, _unitOfWork, NullLogger<ResetPasswordCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_RejectedToken_FailsAndRollsBackWithoutRevokingSessions()
    {
        var userId = Guid.NewGuid();
        _userRepository.ResetPasswordAsync(userId, "bad-token", "NewPass1!", Arg.Any<CancellationToken>())
            .Returns(Result.Failure(UserErrors.InvalidResetToken));

        var result = await _sut.Handle(new ResetPasswordCommand(userId, "bad-token", "NewPass1!"), CancellationToken.None);

        Assert.Equal(UserErrors.InvalidResetToken, result.Error);
        Assert.Equal(1, _unitOfWork.RolledBackTransactions);
        await _refreshTokenRepository.DidNotReceiveWithAnyArgs().GetActiveByUserIdAsync(default, default);
    }

    [Fact]
    public async Task Handle_ValidToken_RevokesActiveSessionsInTheSameTransaction()
    {
        var userId = Guid.NewGuid();
        var activeToken = RefreshToken.Create(userId, "hash", TimeSpan.FromDays(30));
        _userRepository.ResetPasswordAsync(userId, "good-token", "NewPass1!", Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _refreshTokenRepository.GetActiveByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns(new[] { activeToken });

        var result = await _sut.Handle(new ResetPasswordCommand(userId, "good-token", "NewPass1!"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(activeToken.IsRevoked);
        Assert.Equal(1, _unitOfWork.SaveChangesCalls);
        Assert.Equal(1, _unitOfWork.CommittedTransactions);
    }
}
