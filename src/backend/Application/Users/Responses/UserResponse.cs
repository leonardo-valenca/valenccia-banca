using Domain.Users;

namespace Application.Users.Responses
{
    public sealed record UserResponse(
        Guid Id,
        string Name,
        string Email,
        UserRole Role,
        bool IsActive,
        DateTime CreatedAtUtc)
    {
        public static UserResponse From(User user) =>
            new(user.Id, user.Name, user.Email.Value, user.Role, user.IsActive, user.CreatedAtUtc);
    }
}
