using FluentValidation;

namespace Application.Overview.Queries
{
    public sealed class GetOverviewQueryValidator : AbstractValidator<GetOverviewQuery>
    {
        public GetOverviewQueryValidator()
        {
            // Keeps the period arithmetic away from the limits of DateTimeOffset.
            RuleFor(x => x.TodayStart)
                .Must(todayStart => todayStart.Year is >= 2000 and <= 2999)
                .WithMessage("Informe uma data válida.");
        }
    }
}
