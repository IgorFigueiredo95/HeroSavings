using FluentValidation;

namespace HeroSavings.Application.Transactions;

public sealed class UpdateTransactionRequestValidator : AbstractValidator<UpdateTransactionRequest>
{
    public UpdateTransactionRequestValidator()
    {
        RuleFor(request => request.Amount)
            .GreaterThan(0);

        RuleFor(request => request.Currency)
            .NotEmpty()
            .Length(3);

        RuleFor(request => request.Description)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(request => request.MovementTypeId)
            .NotEmpty();
    }
}
