namespace HeroSavings.Application.Common;

public static class BusinessTime
{
    public static readonly TimeSpan FixedOffset = TimeSpan.FromHours(-3);

    public static DateTimeOffset Normalize(DateTimeOffset value)
    {
        return value.ToOffset(FixedOffset);
    }

    public static DateTimeOffset Now()
    {
        return DateTimeOffset.UtcNow.ToOffset(FixedOffset);
    }
}
