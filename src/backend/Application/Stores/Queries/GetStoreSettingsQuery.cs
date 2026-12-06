using Application.Stores.Responses;
using Domain.Common;
using Mediator;

namespace Application.Stores.Queries
{
    public sealed record GetStoreSettingsQuery(Guid StoreId) : IRequest<Result<StoreSettingsResponse>>;
}
