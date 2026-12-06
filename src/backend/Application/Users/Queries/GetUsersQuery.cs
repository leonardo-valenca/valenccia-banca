using Application.Users.Responses;
using Domain.Common;
using Mediator;

namespace Application.Users.Queries
{
    public sealed record GetUsersQuery(Guid StoreId) : IRequest<Result<IReadOnlyList<UserResponse>>>;
}
