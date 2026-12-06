namespace Infrastructure.Persistence
{
    // The store of the signed in user. Null outside a request, as in the provisioning command, where
    // no data owned by a store can be read.
    public interface ICurrentStore
    {
        Guid? StoreId { get; }
    }
}
