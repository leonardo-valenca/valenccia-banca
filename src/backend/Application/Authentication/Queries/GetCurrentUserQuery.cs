using Application.Authentication.Responses;
using Domain.Common;
using Mediator;

namespace Application.Authentication.Queries
{
    public sealed record GetCurrentUserQuery(Guid UserId) : IRequest<Result<AuthenticationResponse>>;
}
