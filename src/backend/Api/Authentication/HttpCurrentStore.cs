using Infrastructure.Persistence;

namespace Api.Authentication
{
    // Read from the access token, like every other use of the store: never from the route or body.
    internal sealed class HttpCurrentStore(IHttpContextAccessor httpContextAccessor) : ICurrentStore
    {
        public Guid? StoreId => httpContextAccessor.HttpContext?.User.GetSessionUser()?.StoreId;
    }
}
