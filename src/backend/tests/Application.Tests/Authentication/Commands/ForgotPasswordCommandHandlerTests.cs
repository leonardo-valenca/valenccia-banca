using Application.Abstractions.Notifications;
using Application.Abstractions.Persistence;
using Application.Authentication;
using Application.Authentication.Commands;
using Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Authentication.Commands;

public class ForgotPasswordCommandHandlerTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IEmailQueue _emailQueue = Substitute.For<IEmailQueue>();
    private readonly PasswordResetCooldown _cooldown = new(new ManualTimeProvider());
    private readonly ForgotPasswordCommandHandler _sut;

    public ForgotPasswordCommandHandlerTests()
    {
        _sut = new ForgotPasswordCommandHandler(_userRepository, _emailQueue, _cooldown, NullLogger<ForgotPasswordCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_NoActiveAccount_SucceedsWithoutQueueingAnEmail()
    {
        _userRepository.GeneratePasswordResetTokenAsync(Arg.Any<Email>(), Arg.Any<CancellationToken>()).Returns((PasswordResetToken?)null);

        var result = await _sut.Handle(new ForgotPasswordCommand("unknown@example.com"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _emailQueue.DidNotReceiveWithAnyArgs().QueuePasswordResetEmail(default!, default!);
    }

    [Fact]
    public async Task Handle_ActiveAccount_QueuesTheResetEmail()
    {
        var token = new PasswordResetToken(Guid.NewGuid(), "reset-token");
        _userRepository.GeneratePasswordResetTokenAsync(Arg.Is<Email>(email => email.Value == "maria@example.com"), Arg.Any<CancellationToken>())
            .Returns(token);

        var result = await _sut.Handle(new ForgotPasswordCommand("Maria@Example.com"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _emailQueue.Received(1).QueuePasswordResetEmail("maria@example.com", token);
    }

    [Fact]
    public async Task Handle_EmailSentWithinTheCooldown_SucceedsWithoutQueueingAnother()
    {
        var token = new PasswordResetToken(Guid.NewGuid(), "reset-token");
        _userRepository.GeneratePasswordResetTokenAsync(Arg.Any<Email>(), Arg.Any<CancellationToken>()).Returns(token);
        _cooldown.TryStart(token.UserId);

        var result = await _sut.Handle(new ForgotPasswordCommand("maria@example.com"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _emailQueue.DidNotReceiveWithAnyArgs().QueuePasswordResetEmail(default!, default!);
    }
}
