using Domain.Common;
using Mediator;

namespace Application.Stores.Commands
{
    public sealed record ProvisionStoreCommand(
        string StoreName,
        string AdministratorName,
        string AdministratorEmail,
        string AdministratorPassword) : IRequest<Result<ProvisionedStore>>;

    public sealed record ProvisionedStore(Guid StoreId, Guid AdministratorId);
}
