using Application.Authentication;
using Domain.Common;
using Domain.Users;

namespace Application.Abstractions.Persistence
{
    public interface IUserRepository
    {
        // Not scoped to a store: only for the user of the current session, never for an id sent by a client.
        Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        // Null when the user doesn't exist or belongs to another store, so callers can't tell the two apart.
        Task<User?> GetInStoreAsync(Guid id, Guid storeId, CancellationToken cancellationToken);

        Task<IReadOnlyList<User>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken);

        // An unknown email, a wrong password, a locked account and an inactive account all fail with
        // InvalidCredentials, so the response never reveals which emails are registered.
        Task<Result<User>> VerifyCredentialsAsync(Email email, string password, CancellationToken cancellationToken);

        // Hashes the password, assigns the role and saves immediately. Fails with EmailAlreadyInUse or WeakPassword.
        Task<Result> CreateAsync(User user, string password, CancellationToken cancellationToken);

        Task SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken);

        Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken);

        // Null when no active account uses the email.
        Task<PasswordResetToken?> GeneratePasswordResetTokenAsync(Email email, CancellationToken cancellationToken);

        // An unknown or inactive user, or an expired, used or tampered token, all fail with
        // InvalidResetToken. A password Identity rejects fails with WeakPassword and leaves the token usable.
        // On success it also ends a lockout, since the user just proved they own the mailbox.
        Task<Result> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken);
    }
}
