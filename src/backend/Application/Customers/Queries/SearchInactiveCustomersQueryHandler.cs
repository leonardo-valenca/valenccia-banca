using Application.Abstractions.Persistence;
using Application.Common;
using Application.Customers.Responses;
using Domain.Common;
using Mediator;

namespace Application.Customers.Queries
{
    public sealed class SearchInactiveCustomersQueryHandler(ICustomerRepository customerRepository, TimeProvider timeProvider)
        : IRequestHandler<SearchInactiveCustomersQuery, Result<PagedResponse<InactiveCustomerResponse>>>
    {
        public async ValueTask<Result<PagedResponse<InactiveCustomerResponse>>> Handle(
            SearchInactiveCustomersQuery request, CancellationToken cancellationToken)
        {
            var beforeUtc = timeProvider.GetUtcNow().UtcDateTime.AddDays(-request.Days);
            var search = new InactiveCustomerSearch(beforeUtc, request.OnlyAcceptingContact, request.Page, request.PageSize);

            return await customerRepository.SearchInactiveAsync(search, cancellationToken);
        }
    }
}
