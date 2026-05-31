using FluentValidation;
using FluentValidation.Results;
using HeroSavings.Application.Common;

namespace HeroSavings.Application.Validation;

internal static class ValidationExtensions
{
    public static async Task ValidateAndThrowAppExceptionAsync<T>(
        this IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken)
    {
        ValidationResult result = await validator.ValidateAsync(instance, cancellationToken);

        if (result.IsValid)
        {
            return;
        }

        Dictionary<string, string[]> errors = result.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).ToArray());

        throw new ValidationFailureException(errors);
    }
}
