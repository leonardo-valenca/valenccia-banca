using Domain.Customers;

namespace Domain.Tests.Customers;

public class CustomerTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly Guid Attendant = Guid.NewGuid();
    private static readonly Guid Administrator = Guid.NewGuid();
    private static readonly DateTime CreatedAt = new(2026, 11, 15, 13, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = CreatedAt.AddDays(3);

    private static Customer NewCustomer(bool acceptsCommercialContact = true) =>
        Customer.Create(StoreId, "Ana Souza", "(51) 99999-0000", "ana@example.com", ContactChannel.WhatsApp, acceptsCommercialContact, Attendant, CreatedAt).Value;

    [Fact]
    public void Create_NormalizesTheDataAndRecordsTheConsentChoice()
    {
        var result = Customer.Create(StoreId, "  Ana   Souza ", "+55 (51) 99999-0000", " ANA@Example.com ", ContactChannel.Email, true, Attendant, CreatedAt);

        Assert.True(result.IsSuccess);
        var customer = result.Value;
        Assert.Equal(("Ana Souza", "51999990000", "ana@example.com"), (customer.Name, customer.Phone, customer.Email));
        Assert.Equal(ContactChannel.Email, customer.PreferredChannel);
        Assert.True(customer.AcceptsCommercialContact);
        Assert.Equal((CreatedAt, Attendant), (customer.CommercialContactRecordedAtUtc, customer.CommercialContactRecordedByUserId));
        Assert.True(customer.IsActive);
        Assert.False(customer.IsAnonymized);
    }

    [Fact]
    public void Create_OnlyTheNameIsRequired()
    {
        var customer = Customer.Create(StoreId, "Ana", " ", null, null, false, Attendant, CreatedAt).Value;

        Assert.Null(customer.Phone);
        Assert.Null(customer.Email);
        Assert.Null(customer.PreferredChannel);
        Assert.False(customer.AcceptsCommercialContact);
    }

    [Theory]
    [InlineData("5133334444", "5133334444")]
    [InlineData("(51) 3333-4444", "5133334444")]
    [InlineData("051 99999 0000", "51999990000")]
    [InlineData("+55 51 99999-0000", "51999990000")]
    [InlineData("55 51 3333 4444", "5133334444")]
    public void NormalizePhone_KeepsTheAreaCodeAndTheNumber(string typed, string expected)
    {
        Assert.Equal(expected, Customer.NormalizePhone(typed).Value);
    }

    [Theory]
    [InlineData("99999-0000")]
    [InlineData("(51) 99999-00000")]
    [InlineData("(00) 9999-0000")]
    [InlineData("51 9999a0000")]
    [InlineData("51/99999-0000")]
    public void NormalizePhone_WithoutAreaCodeOrWithOtherCharacters_Fails(string typed)
    {
        Assert.Equal(CustomerErrors.PhoneInvalid, Customer.NormalizePhone(typed).Error);
    }

    [Fact]
    public void Create_WithoutName_Fails()
    {
        Assert.Equal(CustomerErrors.NameEmpty, Customer.Create(StoreId, "  ", null, null, null, false, Attendant, CreatedAt).Error);
    }

    [Theory]
    [InlineData("ana@")]
    [InlineData("ana souza@example.com")]
    [InlineData("ana.example.com")]
    public void Create_InvalidEmail_Fails(string email)
    {
        Assert.Equal(CustomerErrors.EmailInvalid, Customer.Create(StoreId, "Ana", null, email, null, false, Attendant, CreatedAt).Error);
    }

    [Theory]
    [InlineData(ContactChannel.WhatsApp, null, "ana@example.com")]
    [InlineData(ContactChannel.PhoneCall, null, "ana@example.com")]
    [InlineData(ContactChannel.Email, "51999990000", null)]
    public void Create_PreferredChannelWithoutThatContact_Fails(ContactChannel channel, string? phone, string? email)
    {
        var result = Customer.Create(StoreId, "Ana", phone, email, channel, true, Attendant, CreatedAt);

        Assert.Equal(CustomerErrors.PreferredChannelWithoutContact, result.Error);
    }

    [Fact]
    public void Update_RecordsTheConsentAgainOnlyWhenItChanges()
    {
        var customer = NewCustomer(acceptsCommercialContact: true);

        customer.Update("Ana Souza Lima", "51999990000", "ana@example.com", ContactChannel.WhatsApp, true, Administrator, Later);
        Assert.Equal("Ana Souza Lima", customer.Name);
        Assert.Equal((CreatedAt, Attendant), (customer.CommercialContactRecordedAtUtc, customer.CommercialContactRecordedByUserId));

        customer.Update("Ana Souza Lima", "51999990000", "ana@example.com", ContactChannel.WhatsApp, false, Administrator, Later);
        Assert.False(customer.AcceptsCommercialContact);
        Assert.Equal((Later, Administrator), (customer.CommercialContactRecordedAtUtc, customer.CommercialContactRecordedByUserId));
    }

    [Fact]
    public void Update_InvalidValue_ChangesNothing()
    {
        var customer = NewCustomer();

        var result = customer.Update("Outro nome", "123", "ana@example.com", null, false, Administrator, Later);

        Assert.Equal(CustomerErrors.PhoneInvalid, result.Error);
        Assert.Equal(("Ana Souza", "51999990000"), (customer.Name, customer.Phone));
        Assert.True(customer.AcceptsCommercialContact);
    }

    [Fact]
    public void Anonymize_ErasesThePersonalDataAndWithdrawsTheConsent()
    {
        var customer = NewCustomer();

        Assert.True(customer.Anonymize(Administrator, Later).IsSuccess);

        Assert.Equal(Customer.AnonymizedName, customer.Name);
        Assert.Null(customer.Phone);
        Assert.Null(customer.Email);
        Assert.Null(customer.PreferredChannel);
        Assert.False(customer.AcceptsCommercialContact);
        Assert.Equal((Later, Administrator), (customer.CommercialContactRecordedAtUtc, customer.CommercialContactRecordedByUserId));
        Assert.False(customer.IsActive);
        Assert.True(customer.IsAnonymized);
        Assert.Equal(Later, customer.AnonymizedAtUtc);
    }

    [Fact]
    public void AnonymizedCustomer_CannotBeEditedReactivatedOrAnonymizedAgain()
    {
        var customer = NewCustomer();
        customer.Anonymize(Administrator, Later);

        Assert.Equal(CustomerErrors.Anonymized, customer.Update("Ana", null, null, null, true, Administrator, Later).Error);
        Assert.Equal(CustomerErrors.Anonymized, customer.SetActive(true).Error);
        Assert.Equal(CustomerErrors.Anonymized, customer.Anonymize(Administrator, Later).Error);
        Assert.Equal(Customer.AnonymizedName, customer.Name);
        Assert.True(customer.SetActive(false).IsSuccess);
    }
}
