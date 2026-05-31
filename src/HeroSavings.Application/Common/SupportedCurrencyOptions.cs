namespace HeroSavings.Application.Common;

public sealed class SupportedCurrencyOptions
{
    public const string SectionName = "SupportedCurrencies";

    public string[] Values { get; set; } = ["BRL"];

    public HashSet<string> ToNormalizedSet()
    {
        return Values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim().ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
