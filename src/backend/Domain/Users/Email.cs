using System.Text.RegularExpressions;
using Domain.Common;

namespace Domain.Users
{
    public sealed partial record Email
    {
        // Identity stores Email and NormalizedEmail as nvarchar(256).
        private const int MaxLength = 256;

        public string Value { get; }

        private Email(string value)
        {
            Value = value;
        }

        public static Result<Email> Create(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return Result.Failure<Email>(UserErrors.EmailEmpty);

            var normalized = value.Trim().ToLowerInvariant();

            if (normalized.Length > MaxLength)
                return Result.Failure<Email>(UserErrors.EmailTooLong);

            if (!EmailRegex().IsMatch(normalized))
                return Result.Failure<Email>(UserErrors.EmailInvalidFormat);

            return Result.Success(new Email(normalized));
        }

        // Skips validation, so it is only for values read back from the database.
        public static Email FromPersistence(string value)
        {
            return new Email(value);
        }

        public override string ToString() => Value;

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
        private static partial Regex EmailRegex();
    }
}
