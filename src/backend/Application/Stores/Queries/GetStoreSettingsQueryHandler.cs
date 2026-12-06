using Application.Abstractions.Persistence;
using Application.Stores.Responses;
using Domain.Common;
using Domain.Stores;
using Mediator;

namespace Application.Stores.Queries
{
    public sealed class GetStoreSettingsQueryHandler(IStoreRepository storeRepository)
        : IRequestHandler<GetStoreSettingsQuery, Result<StoreSettingsResponse>>
    {
        public async ValueTask<Result<StoreSettingsResponse>> Handle(GetStoreSettingsQuery request, CancellationToken cancellationToken)
        {
            var store = await storeRepository.GetByIdAsync(request.StoreId, cancellationToken);
            if (store is null)
                return Result.Failure<StoreSettingsResponse>(StoreErrors.NotFound);

            return new StoreSettingsResponse(store.Name, store.LowStockThreshold);
        }
    }
}
