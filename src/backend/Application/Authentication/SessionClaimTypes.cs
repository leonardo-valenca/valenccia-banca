namespace Application.Authentication
{
    // The store a session belongs to comes only from these claims, never from the request itself.
    public static class SessionClaimTypes
    {
        public const string StoreId = "store_id";

        public const string Role = "role";
    }
}
