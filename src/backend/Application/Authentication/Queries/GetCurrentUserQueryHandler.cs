using Application.Abstractions.Persistence;
using Application.Authentication.Responses;
using Domain.Common;
using Domain.Users;
using Mediator;

namespace Application.Authentication.Queries
{
    // Read from the database rather than the token claims, so a renamed store or a deactivated
    // user shows up on the next page load instead of when the access token expires.
    public sealed class GetCurrentUserQueryHandler(IUserRepository userRepository, IStoreRepository storeRepository)
        : IRequestHandler<GetCurrentUserQuery, Result<AuthenticationResponse>>
    {
        public async ValueTask<Result<AuthenticationResponse>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
        {
            var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (user is null || !user.IsActive)
                return Result.Failure<AuthenticationResponse>(UserErrors.NotFound);

            return await SessionResponses.ForUserAsync(user, storeRepository, cancellationToken);
        }
    }
}
