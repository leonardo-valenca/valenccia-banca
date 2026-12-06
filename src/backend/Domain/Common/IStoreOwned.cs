namespace Domain.Common
{
    // Data that belongs to a single store. The persistence layer only reads and writes it for the
    // store of the signed in user.
    public interface IStoreOwned
    {
        Guid StoreId { get; }
    }
}
