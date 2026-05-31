using FluentAssertions;
using HeroSavings.Application.Common;
using HeroSavings.Infrastructure.Persistence;

namespace HeroSavings.Tests;

public sealed class UtcDateTimeOffsetConverterTests
{
    [Fact]
    public void ConvertToProvider_transforms_fixed_offset_value_to_utc()
    {
        UtcDateTimeOffsetConverter converter = new();
        DateTimeOffset value = new(2026, 5, 28, 10, 30, 0, BusinessTime.FixedOffset);

        DateTimeOffset providerValue = converter.ConvertToProviderExpression.Compile()(value);

        providerValue.Offset.Should().Be(TimeSpan.Zero);
        providerValue.UtcDateTime.Should().Be(value.UtcDateTime);
    }

    [Fact]
    public void ConvertFromProvider_restores_value_to_business_offset()
    {
        UtcDateTimeOffsetConverter converter = new();
        DateTimeOffset providerValue = new(2026, 5, 28, 13, 30, 0, TimeSpan.Zero);

        DateTimeOffset modelValue = converter.ConvertFromProviderExpression.Compile()(providerValue);

        modelValue.Offset.Should().Be(BusinessTime.FixedOffset);
        modelValue.UtcDateTime.Should().Be(providerValue.UtcDateTime);
    }
}
