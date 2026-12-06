using Application.Abstractions.Persistence;
using Application.Users.Responses;
using Domain.Common;
using Domain.Users;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Users.Commands
{
    public sealed class CreateUserCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ILogger<CreateUserCommandHandler> logger) : IRequestHandler<CreateUserCommand, Result<UserResponse>>
    {
        public async ValueTask<Result<UserResponse>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            var emailResult = Email.Create(request.Email);
            if (emailResult.IsFailure)
                return Result.Failure<UserResponse>(emailResult.Error);

            var userResult = User.Create(request.StoreId, request.Name, emailResult.Value, request.Role);
            if (userResult.IsFailure)
                return Result.Failure<UserResponse>(userResult.Error);

            var user = userResult.Value;

            // Creating the account and assigning its role are separate saves inside Identity.
            var created = await unitOfWork.ExecuteInTransactionAsync(
                transactionToken => userRepository.CreateAsync(user, request.Password, transactionToken),
                cancellationToken);

            if (created.IsFailure)
                return Result.Failure<UserResponse>(created.Error);

            logger.UserCreated(user.Id, user.StoreId, request.ActingUserId);

            return UserResponse.From(user);
        }
    }
}
