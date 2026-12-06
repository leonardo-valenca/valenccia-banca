using Domain.Common;
using Mediator;

namespace Application.Authentication.Commands
{
    public sealed record ResetPasswordCommand(Guid UserId, string Token, string NewPassword) : IRequest<Result>;
}
