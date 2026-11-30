namespace ZeUnit.Assertions;

public static class ComparableAssertions
{
    public static Fact<TType> IsGreaterThan<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
        => new Fact<TType>(actual).IsGreaterThan(threshold);

    public static Fact<TType> IsGreaterThan<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        var ok = result.Value is not null && result.Value.CompareTo(threshold) > 0;
        return (Fact<TType>)result.Assert(ok
            ? new AssertPassed($"Value '{result.Value}' is greater than '{threshold}'.")
            : new AssertFailed($"Value '{result.Value}' was expected to be greater than '{threshold}'."));
    }

    public static Fact<TType> IsGreaterThanOrEqualTo<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
        => new Fact<TType>(actual).IsGreaterThanOrEqualTo(threshold);

    public static Fact<TType> IsGreaterThanOrEqualTo<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        var ok = result.Value is not null && result.Value.CompareTo(threshold) >= 0;
        return (Fact<TType>)result.Assert(ok
            ? new AssertPassed($"Value '{result.Value}' is greater than or equal to '{threshold}'.")
            : new AssertFailed($"Value '{result.Value}' was expected to be greater than or equal to '{threshold}'."));
    }

    public static Fact<TType> IsLessThan<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
        => new Fact<TType>(actual).IsLessThan(threshold);

    public static Fact<TType> IsLessThan<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        var ok = result.Value is not null && result.Value.CompareTo(threshold) < 0;
        return (Fact<TType>)result.Assert(ok
            ? new AssertPassed($"Value '{result.Value}' is less than '{threshold}'.")
            : new AssertFailed($"Value '{result.Value}' was expected to be less than '{threshold}'."));
    }

    public static Fact<TType> IsLessThanOrEqualTo<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
        => new Fact<TType>(actual).IsLessThanOrEqualTo(threshold);

    public static Fact<TType> IsLessThanOrEqualTo<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        var ok = result.Value is not null && result.Value.CompareTo(threshold) <= 0;
        return (Fact<TType>)result.Assert(ok
            ? new AssertPassed($"Value '{result.Value}' is less than or equal to '{threshold}'.")
            : new AssertFailed($"Value '{result.Value}' was expected to be less than or equal to '{threshold}'."));
    }

    public static Fact<TType> IsBetween<TType>(this TType actual, TType min, TType max)
        where TType : IComparable<TType>
        => new Fact<TType>(actual).IsBetween(min, max);

    public static Fact<TType> IsBetween<TType>(this Fact<TType> result, TType min, TType max)
        where TType : IComparable<TType>
    {
        var ok = result.Value is not null
            && result.Value.CompareTo(min) >= 0
            && result.Value.CompareTo(max) <= 0;
        return (Fact<TType>)result.Assert(ok
            ? new AssertPassed($"Value '{result.Value}' is between '{min}' and '{max}'.")
            : new AssertFailed($"Value '{result.Value}' was expected to be between '{min}' and '{max}'."));
    }
}
