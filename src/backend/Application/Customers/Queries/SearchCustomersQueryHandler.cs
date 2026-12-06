using Application.Abstractions.Persistence;
using Application.Common;
using Application.Customers.Responses;
using Domain.Common;
using Mediator;

namespace Application.Customers.Queries
{
    public sealed class SearchCustomersQueryHandler(ICustomerRepository customerRepository)
        : IRequestHandler<SearchCustomersQuery, Result<PagedResponse<CustomerListItemResponse>>>
    {
        public async ValueTask<Result<PagedResponse<CustomerListItemResponse>>> Handle(SearchCustomersQuery request, CancellationToken cancellationToken)
        {
            var search = new CustomerSearch(request.Search?.Trim(), request.IsActive, request.Page, request.PageSize);
            return await customerRepository.SearchAsync(search, cancellationToken);
        }
    }
}
