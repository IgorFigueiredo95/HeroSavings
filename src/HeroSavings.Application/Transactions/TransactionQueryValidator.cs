using FluentValidation;

namespace HeroSavings.Application.Transactions;

public sealed class TransactionQueryValidator : AbstractValidator<TransactionQuery>
{
    public TransactionQueryValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, 200);

        RuleFor(query => query.To)
            .GreaterThanOrEqualTo(query => query.From!.Value)
            .When(query => query.From.HasValue && query.To.HasValue);

        RuleFor(query => query.MaxAmount)
            .GreaterThanOrEqualTo(query => query.MinAmount!.Value)
            .When(query => query.MinAmount.HasValue && query.MaxAmount.HasValue);

        RuleFor(query => query.Currency)
            .Length(3)
            .When(query => !string.IsNullOrWhiteSpace(query.Currency));
    }
}
