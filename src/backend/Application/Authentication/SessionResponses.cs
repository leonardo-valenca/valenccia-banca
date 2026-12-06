using Application.Abstractions.Persistence;
using Application.Authentication.Responses;
using Domain.Users;

namespace Application.Authentication
{
    internal static class SessionResponses
    {
        public static async Task<AuthenticationResponse> ForUserAsync(User user, IStoreRepository storeRepository, CancellationToken cancellationToken)
        {
            // Every user row references its store through a foreign key, so a missing store is a bug.
            var store = await storeRepository.GetByIdAsync(user.StoreId, cancellationToken)
                ?? throw new InvalidOperationException($"Store {user.StoreId} of user {user.Id} does not exist.");

            return new AuthenticationResponse(user.Id, user.Email.Value, user.Name, user.Role, store.Name);
        }
    }
}
