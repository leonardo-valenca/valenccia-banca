using Application.Users.Responses;
using Domain.Common;
using Domain.Users;
using Mediator;

namespace Application.Users.Commands
{
    public sealed record CreateUserCommand(
        Guid StoreId,
        Guid ActingUserId,
        string Name,
        string Email,
        UserRole Role,
        string Password) : IRequest<Result<UserResponse>>;
}
