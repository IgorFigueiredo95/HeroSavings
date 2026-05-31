namespace HeroSavings.Application.Common;

public sealed class ValidationFailureException : AppException
{
    public ValidationFailureException(IDictionary<string, string[]> errors)
        : base("Validation failed.")
    {
        Errors = errors;
    }

    public IDictionary<string, string[]> Errors { get; }
}
