using Application.Abstractions.Persistence;
using Application.Overview.Responses;
using Domain.Common;
using Domain.Stores;
using Mediator;

namespace Application.Overview.Queries
{
    public sealed class GetOverviewQueryHandler(
        IStoreRepository storeRepository,
        ISaleRepository saleRepository,
        IStockRepository stockRepository) : IRequestHandler<GetOverviewQuery, Result<OverviewResponse>>
    {
        private const int BestSellingCount = 5;
        private const int LowStockListSize = 10;

        public async ValueTask<Result<OverviewResponse>> Handle(GetOverviewQuery request, CancellationToken cancellationToken)
        {
            var store = await storeRepository.GetByIdAsync(request.StoreId, cancellationToken);
            if (store is null)
                return Result.Failure<OverviewResponse>(StoreErrors.NotFound);

            var todayStartUtc = request.TodayStart.UtcDateTime;
            var endUtc = todayStartUtc.AddDays(1);
            var last7DaysStartUtc = endUtc.AddDays(-7);
            var last30DaysStartUtc = endUtc.AddDays(-30);

            var today = await saleRepository.SummarizeAsync(todayStartUtc, endUtc, cancellationToken);
            var last7Days = await saleRepository.SummarizeAsync(last7DaysStartUtc, endUtc, cancellationToken);
            var last30Days = await saleRepository.SummarizeAsync(last30DaysStartUtc, endUtc, cancellationToken);
            var bestSelling = await saleRepository.GetBestSellingVariantsAsync(last30DaysStartUtc, endUtc, BestSellingCount, cancellationToken);
            var stock = await stockRepository.SummarizeAsync(LowStockListSize, cancellationToken);

            return new OverviewResponse(
                today,
                last7Days,
                last30Days,
                bestSelling,
                new StockOverviewResponse(
                    stock.VariantCount,
                    stock.PieceCount,
                    stock.OutOfStockCount,
                    store.LowStockThreshold,
                    stock.LowStockCount,
                    stock.LowStockVariants));
        }
    }
}
