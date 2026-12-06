using System.Linq.Expressions;
using System.Text;
using Application.Abstractions.Persistence;
using Application.Authentication;
using Domain.Common;
using Domain.Users;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Repositories
{
    internal sealed class UserRepository(
        AppDbContext dbContext,
        UserManager<AppIdentityUser> userManager,
        SignInManager<AppIdentityUser> signInManager,
        DummyPasswordHash dummyPasswordHash,
        ILogger<UserRepository> logger) : IUserRepository
    {
        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var rows = await LoadAsync(user => user.Id == id, cancellationToken);
            return rows.SingleOrDefault();
        }

        public async Task<User?> GetInStoreAsync(Guid id, Guid storeId, CancellationToken cancellationToken)
        {
            var rows = await LoadAsync(user => user.Id == id && user.StoreId == storeId, cancellationToken);
            return rows.SingleOrDefault();
        }

        public async Task<IReadOnlyList<User>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken)
        {
            return await LoadAsync(user => user.StoreId == storeId, cancellationToken);
        }

        public async Task<Result<User>> VerifyCredentialsAsync(Email email, string password, CancellationToken cancellationToken)
        {
            var identityUser = await userManager.FindByEmailAsync(email.Value);
            if (identityUser is null)
            {
                dummyPasswordHash.Check(password);

                // Logged like a wrong password: a credential stuffing sweep shows up as failures
                // against unknown and registered emails alike.
                logger.LoginFailedWrongPassword(email.Value);
                return Result.Failure<User>(UserErrors.InvalidCredentials);
            }

            // Identity skips the password check for a locked account, which would make it answer
            // faster than any other.
            if (await userManager.IsLockedOutAsync(identityUser))
            {
                dummyPasswordHash.Check(password);
                logger.AccountLockedOut(email.Value);
                return Result.Failure<User>(UserErrors.InvalidCredentials);
            }

            var result = await signInManager.CheckPasswordSignInAsync(identityUser, password, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                // The response stays generic. Only the log tells a lockout apart from a wrong password.
                if (result.IsLockedOut)
                    logger.AccountLockedOut(email.Value);
                else
                    logger.LoginFailedWrongPassword(email.Value);

                return Result.Failure<User>(UserErrors.InvalidCredentials);
            }

            // Checked after the password, so an inactive account answers exactly like a wrong
            // password and takes as long to do it.
            if (!identityUser.IsActive)
            {
                logger.LoginBlockedInactiveAccount(email.Value);
                return Result.Failure<User>(UserErrors.InvalidCredentials);
            }

            var user = await GetByIdAsync(identityUser.Id, cancellationToken)
                ?? throw new InvalidOperationException($"User {identityUser.Id} has no role assigned.");

            return user;
        }

        public async Task<Result> CreateAsync(User user, string password, CancellationToken cancellationToken)
        {
            var identityUser = new AppIdentityUser
            {
                Id = user.Id,
                StoreId = user.StoreId,
                Email = user.Email.Value,
                UserName = user.Email.Value,
                // Accounts are created by an administrator who knows the address; there is no
                // confirmation email to send.
                EmailConfirmed = true,
                Name = user.Name,
                IsActive = user.IsActive,
                CreatedAtUtc = user.CreatedAtUtc,
            };

            var createResult = await userManager.CreateAsync(identityUser, password);
            if (!createResult.Succeeded)
            {
                if (createResult.Errors.Any(error => error.Code is "DuplicateUserName" or "DuplicateEmail"))
                    return Result.Failure(UserErrors.EmailAlreadyInUse);

                return Result.Failure(UserErrors.WeakPassword);
            }

            var roleResult = await userManager.AddToRoleAsync(identityUser, user.Role.ToString());
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Could not assign role {user.Role} to user {user.Id}: {DescribeErrors(roleResult)}");

            return Result.Success();
        }

        public async Task SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken)
        {
            var identityUser = await userManager.FindByIdAsync(id.ToString())
                ?? throw new InvalidOperationException($"User {id} does not exist.");

            identityUser.IsActive = isActive;

            var result = await userManager.UpdateAsync(identityUser);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not update user {id}: {DescribeErrors(result)}");
        }

        public async Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
        {
            var identityUser = await userManager.FindByIdAsync(userId.ToString());
            if (identityUser is null)
                return Result.Failure(UserErrors.CurrentPasswordIncorrect);

            var result = await userManager.ChangePasswordAsync(identityUser, currentPassword, newPassword);
            if (result.Succeeded)
                return Result.Success();

            if (result.Errors.Any(error => error.Code == "PasswordMismatch"))
                return Result.Failure(UserErrors.CurrentPasswordIncorrect);

            return Result.Failure(UserErrors.WeakPassword);
        }

        public async Task<PasswordResetToken?> GeneratePasswordResetTokenAsync(Email email, CancellationToken cancellationToken)
        {
            var identityUser = await userManager.FindByEmailAsync(email.Value);
            if (identityUser is not { IsActive: true })
                return null;

            // Identity returns standard Base64, whose '+', '/' and '=' would need escaping in a link.
            var token = await userManager.GeneratePasswordResetTokenAsync(identityUser);
            return new PasswordResetToken(identityUser.Id, WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)));
        }

        public async Task<Result> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken)
        {
            var identityUser = await userManager.FindByIdAsync(userId.ToString());

            // Checked here as well, because a link sent before the account was deactivated is still signed.
            if (identityUser is not { IsActive: true } || DecodeResetToken(token) is not { } identityToken)
                return Result.Failure(UserErrors.InvalidResetToken);

            // Identity checks the token before the password, so a rejected password leaves the token usable.
            var result = await userManager.ResetPasswordAsync(identityUser, identityToken, newPassword);
            if (!result.Succeeded)
            {
                return result.Errors.Any(error => error.Code == "InvalidToken")
                    ? Result.Failure(UserErrors.InvalidResetToken)
                    : Result.Failure(UserErrors.WeakPassword);
            }

            identityUser.AccessFailedCount = 0;
            identityUser.LockoutEnd = null;

            var unlockResult = await userManager.UpdateAsync(identityUser);
            if (!unlockResult.Succeeded)
                throw new InvalidOperationException($"Could not clear the lockout of user {userId}: {DescribeErrors(unlockResult)}");

            return Result.Success();
        }

        private static string? DecodeResetToken(string token)
        {
            try
            {
                return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private async Task<List<User>> LoadAsync(Expression<Func<AppIdentityUser, bool>> predicate, CancellationToken cancellationToken)
        {
            var rows = await (
                from user in dbContext.Users.Where(predicate)
                join userRole in dbContext.UserRoles on user.Id equals userRole.UserId
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                orderby user.Name
                select new UserRow(user.Id, user.StoreId, user.Email!, user.Name, role.Name!, user.IsActive, user.CreatedAtUtc))
                .ToListAsync(cancellationToken);

            return rows
                .Select(row => User.FromPersistence(
                    row.Id,
                    row.StoreId,
                    Email.FromPersistence(row.Email),
                    row.Name,
                    Enum.Parse<UserRole>(row.RoleName),
                    row.IsActive,
                    row.CreatedAtUtc))
                .ToList();
        }

        private static string DescribeErrors(IdentityResult result) =>
            string.Join(", ", result.Errors.Select(error => error.Code));

        private sealed record UserRow(Guid Id, Guid StoreId, string Email, string Name, string RoleName, bool IsActive, DateTime CreatedAtUtc);
    }
}
