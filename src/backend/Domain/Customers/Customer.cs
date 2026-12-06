using Domain.Catalog;
using Domain.Common;
using EmailAddress = Domain.Users.Email;

namespace Domain.Customers
{
    // Only the personal data the store uses: a name and, when the customer gives them, a phone and an
    // email. Whether the customer accepts commercial contact is recorded with the date and the user
    // who recorded it, as evidence of the consent.
    public sealed class Customer : IStoreOwned
    {
        public const int NameMaxLength = 100;
        public const int PhoneMaxLength = 11;

        // Room for a phone typed with the country code, spaces and punctuation.
        public const int PhoneInputMaxLength = 30;
        public const int EmailMaxLength = 256;
        public const string AnonymizedName = "Cliente anonimizado";

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public string Name { get; private set; } = null!;

        // Digits only, area code included.
        public string? Phone { get; private set; }

        public string? Email { get; private set; }

        public ContactChannel? PreferredChannel { get; private set; }

        public bool AcceptsCommercialContact { get; private set; }

        public DateTime CommercialContactRecordedAtUtc { get; private set; }

        public Guid CommercialContactRecordedByUserId { get; private set; }

        // Inactive customers are no longer offered when registering a sale.
        public bool IsActive { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public DateTime? AnonymizedAtUtc { get; private set; }

        public bool IsAnonymized => AnonymizedAtUtc is not null;

        private Customer() { }

        public static Result<Customer> Create(
            Guid storeId,
            string? name,
            string? phone,
            string? email,
            ContactChannel? preferredChannel,
            bool acceptsCommercialContact,
            Guid userId,
            DateTime nowUtc)
        {
            var detailsResult = Validate(name, phone, email, preferredChannel);
            if (detailsResult.IsFailure)
                return Result.Failure<Customer>(detailsResult.Error);

            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                StoreId = storeId,
                IsActive = true,
                CreatedAtUtc = nowUtc
            };

            customer.Apply(detailsResult.Value);
            customer.RecordCommercialContact(acceptsCommercialContact, userId, nowUtc);
            return customer;
        }

        // The consent is recorded again only when it changes, so its date tells when the customer
        // last gave or withdrew it.
        public Result Update(
            string? name,
            string? phone,
            string? email,
            ContactChannel? preferredChannel,
            bool acceptsCommercialContact,
            Guid userId,
            DateTime nowUtc)
        {
            if (IsAnonymized)
                return Result.Failure(CustomerErrors.Anonymized);

            var detailsResult = Validate(name, phone, email, preferredChannel);
            if (detailsResult.IsFailure)
                return detailsResult;

            Apply(detailsResult.Value);

            if (acceptsCommercialContact != AcceptsCommercialContact)
                RecordCommercialContact(acceptsCommercialContact, userId, nowUtc);

            return Result.Success();
        }

        public Result SetActive(bool isActive)
        {
            if (IsAnonymized && isActive)
                return Result.Failure(CustomerErrors.Anonymized);

            IsActive = isActive;
            return Result.Success();
        }

        // Erases the personal data of a customer whose purchases must stay in the store's history.
        public Result Anonymize(Guid userId, DateTime nowUtc)
        {
            if (IsAnonymized)
                return Result.Failure(CustomerErrors.Anonymized);

            Apply(new CustomerDetails(AnonymizedName, Phone: null, Email: null, PreferredChannel: null));
            RecordCommercialContact(false, userId, nowUtc);
            IsActive = false;
            AnonymizedAtUtc = nowUtc;
            return Result.Success();
        }

        // Accepts a Brazilian number typed with spaces, parentheses, hyphens, the country code or a
        // leading zero, and keeps the area code and the number.
        public static Result<string?> NormalizePhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return Result.Success<string?>(null);

            var digits = new string(phone.Where(character => !" ().+-".Contains(character)).ToArray());
            if (!digits.All(char.IsAsciiDigit))
                return Result.Failure<string?>(CustomerErrors.PhoneInvalid);

            if (digits.Length is 12 or 13 && digits.StartsWith("55", StringComparison.Ordinal))
                digits = digits[2..];
            else if (digits.Length is 11 or 12 && digits[0] == '0')
                digits = digits[1..];

            if (digits.Length is not (10 or 11) || digits[0] == '0')
                return Result.Failure<string?>(CustomerErrors.PhoneInvalid);

            return digits;
        }

        private static Result<CustomerDetails> Validate(string? name, string? phone, string? email, ContactChannel? preferredChannel)
        {
            var collapsedName = CatalogText.Collapse(name);
            if (collapsedName.Length == 0)
                return Result.Failure<CustomerDetails>(CustomerErrors.NameEmpty);

            if (collapsedName.Length > NameMaxLength)
                return Result.Failure<CustomerDetails>(CustomerErrors.NameTooLong);

            var phoneResult = NormalizePhone(phone);
            if (phoneResult.IsFailure)
                return Result.Failure<CustomerDetails>(phoneResult.Error);

            string? normalizedEmail = null;
            if (!string.IsNullOrWhiteSpace(email))
            {
                var emailResult = EmailAddress.Create(email);
                if (emailResult.IsFailure)
                    return Result.Failure<CustomerDetails>(CustomerErrors.EmailInvalid);

                normalizedEmail = emailResult.Value.Value;
            }

            var contactMissing = preferredChannel switch
            {
                ContactChannel.WhatsApp or ContactChannel.PhoneCall => phoneResult.Value is null,
                ContactChannel.Email => normalizedEmail is null,
                _ => false
            };
            if (contactMissing)
                return Result.Failure<CustomerDetails>(CustomerErrors.PreferredChannelWithoutContact);

            return new CustomerDetails(collapsedName, phoneResult.Value, normalizedEmail, preferredChannel);
        }

        private void Apply(CustomerDetails details)
        {
            Name = details.Name;
            Phone = details.Phone;
            Email = details.Email;
            PreferredChannel = details.PreferredChannel;
        }

        private void RecordCommercialContact(bool accepts, Guid userId, DateTime nowUtc)
        {
            AcceptsCommercialContact = accepts;
            CommercialContactRecordedAtUtc = nowUtc;
            CommercialContactRecordedByUserId = userId;
        }

        private sealed record CustomerDetails(string Name, string? Phone, string? Email, ContactChannel? PreferredChannel);
    }
}
