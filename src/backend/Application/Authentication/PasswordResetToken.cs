namespace Application.Authentication
{
    // Value is opaque to the application and safe to place in a URL as is.
    public sealed record PasswordResetToken(Guid UserId, string Value);
}
