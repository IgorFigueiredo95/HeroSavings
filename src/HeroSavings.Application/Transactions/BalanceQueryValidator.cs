using FluentValidation;

namespace HeroSavings.Application.Transactions;

public sealed class BalanceQueryValidator : AbstractValidator<BalanceQuery>
{
    public BalanceQueryValidator()
    {
        RuleFor(query => query.GroupBy)
            .IsInEnum();

        RuleFor(query => query.To)
            .GreaterThanOrEqualTo(query => query.From);

        RuleFor(query => query.Currency)
            .Length(3)
            .When(query => !string.IsNullOrWhiteSpace(query.Currency));
    }
}
