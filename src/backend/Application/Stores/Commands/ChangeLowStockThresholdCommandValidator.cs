using Domain.Stores;
using FluentValidation;

namespace Application.Stores.Commands
{
    public sealed class ChangeLowStockThresholdCommandValidator : AbstractValidator<ChangeLowStockThresholdCommand>
    {
        public ChangeLowStockThresholdCommandValidator()
        {
            RuleFor(x => x.LowStockThreshold)
                .InclusiveBetween(0, Store.MaxLowStockThreshold)
                .WithMessage(StoreErrors.LowStockThresholdOutOfRange.Message);
        }
    }
}
