using Domain.Common;

namespace Domain.Stores
{
    public sealed class Store
    {
        public const int NameMaxLength = 100;

        // A variant with fewer pieces than the limit is flagged. With 2, the last piece and a sold out
        // variant show up; 0 turns the alert off, since no balance is below it.
        public const int DefaultLowStockThreshold = 2;
        public const int MaxLowStockThreshold = 999;

        public Guid Id { get; private set; }

        public string Name { get; private set; } = null!;

        public int LowStockThreshold { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        private Store() { }

        public static Result<Store> Create(string? name)
        {
            var nameResult = ValidateName(name);
            if (nameResult.IsFailure)
                return Result.Failure<Store>(nameResult.Error);

            return new Store
            {
                Id = Guid.NewGuid(),
                Name = nameResult.Value,
                LowStockThreshold = DefaultLowStockThreshold,
                CreatedAtUtc = DateTime.UtcNow
            };
        }

        public Result Rename(string? name)
        {
            var nameResult = ValidateName(name);
            if (nameResult.IsFailure)
                return nameResult;

            Name = nameResult.Value;
            return Result.Success();
        }

        public Result ChangeLowStockThreshold(int threshold)
        {
            if (threshold is < 0 or > MaxLowStockThreshold)
                return Result.Failure(StoreErrors.LowStockThresholdOutOfRange);

            LowStockThreshold = threshold;
            return Result.Success();
        }

        private static Result<string> ValidateName(string? name)
        {
            var trimmed = name?.Trim();

            if (string.IsNullOrEmpty(trimmed))
                return Result.Failure<string>(StoreErrors.NameEmpty);

            if (trimmed.Length > NameMaxLength)
                return Result.Failure<string>(StoreErrors.NameTooLong);

            return trimmed;
        }
    }
}
