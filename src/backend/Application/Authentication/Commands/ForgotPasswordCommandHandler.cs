using Application.Abstractions.Notifications;
using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Users;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Authentication.Commands
{
    // Always succeeds, so the response never tells whether the email belongs to an active account.
    public sealed class ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IEmailQueue emailQueue,
        PasswordResetCooldown cooldown,
        ILogger<ForgotPasswordCommandHandler> logger) : IRequestHandler<ForgotPasswordCommand, Result>
    {
        public async ValueTask<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
        {
            var emailResult = Email.Create(request.Email);
            if (emailResult.IsFailure)
                return Result.Success();

            logger.PasswordResetRequested(emailResult.Value.Value);

            var token = await userRepository.GeneratePasswordResetTokenAsync(emailResult.Value, cancellationToken);
            if (token is null)
                return Result.Success();

            if (cooldown.TryStart(token.UserId))
                emailQueue.QueuePasswordResetEmail(emailResult.Value.Value, token);
            else
                logger.PasswordResetEmailSuppressed(token.UserId, PasswordResetCooldown.Period.TotalMinutes);

            return Result.Success();
        }
    }
}
