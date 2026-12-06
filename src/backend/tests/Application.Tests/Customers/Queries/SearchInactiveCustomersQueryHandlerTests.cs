using Application.Abstractions.Persistence;
using Application.Common;
using Application.Customers.Queries;
using Application.Customers.Responses;
using NSubstitute;

namespace Application.Tests.Customers.Queries;

public class SearchInactiveCustomersQueryHandlerTests
{
    private readonly ICustomerRepository _customerRepository = Substitute.For<ICustomerRepository>();
    private readonly ManualTimeProvider _timeProvider = new();
    private readonly SearchInactiveCustomersQueryHandler _sut;

    public SearchInactiveCustomersQueryHandlerTests()
    {
        _sut = new SearchInactiveCustomersQueryHandler(_customerRepository, _timeProvider);
        _customerRepository.SearchInactiveAsync(Arg.Any<InactiveCustomerSearch>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResponse<InactiveCustomerResponse>([], 0, 1, 20));
    }

    [Fact]
    public async Task Handle_CountsThePeriodBackFromTheServerClock()
    {
        await _sut.Handle(new SearchInactiveCustomersQuery(90, OnlyAcceptingContact: true, Page: 2, PageSize: 20), CancellationToken.None);

        var expectedBefore = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-90);
        await _customerRepository.Received(1).SearchInactiveAsync(
            new InactiveCustomerSearch(expectedBefore, true, 2, 20), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3651)]
    public void Validator_RefusesAPeriodOutsideOneDayToTenYears(int days)
    {
        var result = new SearchInactiveCustomersQueryValidator().Validate(new SearchInactiveCustomersQuery(days, false, 1, 20));

        Assert.Equal("Days", Assert.Single(result.Errors).PropertyName);
    }
}
