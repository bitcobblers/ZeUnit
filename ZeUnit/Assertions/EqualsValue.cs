namespace ZeUnit.Assertions;

public static class EqualsValue
{
    public static Fact<TType> Is<TType>(this TType actual, TType expected)
        where TType : IEquatable<TType>
    {
        return new Fact<TType>(actual).Is(expected);        
    }

    public static Fact<TType> Is<TType>(this Fact<TType> result, TType expected)
    {
        var matched = EqualityComparer<TType>.Default.Equals(result.Value, expected);
        var actualText = result.Value?.ToString() ?? "null";
        var expectedText = expected?.ToString() ?? "null";

        return (Fact<TType>)result.Assert(matched
            ? new AssertPassed($"Value '{expectedText}' matched expected results.")
            : new AssertFailed($"Value '{actualText}' didn't match the expected value '{expectedText}'."));
    }
}