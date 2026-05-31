using FluentValidation;
using HeroSavings.Domain.Enums;

namespace HeroSavings.Application.MovementTypes;

public sealed class UpdateMovementTypeRequestValidator : AbstractValidator<UpdateMovementTypeRequest>
{
    public UpdateMovementTypeRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(120);

        RuleFor(request => request.Direction)
            .IsInEnum()
            .Must(direction => direction is MovementDirection.Income or MovementDirection.Expense);
    }
}
