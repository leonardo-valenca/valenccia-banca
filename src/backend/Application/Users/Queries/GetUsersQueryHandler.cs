using Application.Abstractions.Persistence;
using Application.Users.Responses;
using Domain.Common;
using Mediator;

namespace Application.Users.Queries
{
    public sealed class GetUsersQueryHandler(IUserRepository userRepository)
        : IRequestHandler<GetUsersQuery, Result<IReadOnlyList<UserResponse>>>
    {
        public async ValueTask<Result<IReadOnlyList<UserResponse>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
        {
            var users = await userRepository.ListByStoreAsync(request.StoreId, cancellationToken);
            return Result.Success<IReadOnlyList<UserResponse>>(users.Select(UserResponse.From).ToList());
        }
    }
}
