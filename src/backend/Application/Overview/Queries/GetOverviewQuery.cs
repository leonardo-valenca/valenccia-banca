using Application.Overview.Responses;
using Domain.Common;
using Mediator;

namespace Application.Overview.Queries
{
    // TodayStart is the start of the current day in the client's time zone, which the server does not
    // know. The last 7 and 30 days end with today and are counted in whole days of 24 hours.
    public sealed record GetOverviewQuery(Guid StoreId, DateTimeOffset TodayStart) : IRequest<Result<OverviewResponse>>;
}
