using Domain.Users;

namespace Application.Authentication.Responses
{
    public sealed record AuthenticationResponse(
        Guid Id,
        string Email,
        string Name,
        UserRole Role,
        string StoreName
    );
}
