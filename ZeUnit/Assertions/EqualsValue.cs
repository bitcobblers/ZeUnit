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

    public static Fact<TType> IsNot<TType>(this TType actual, TType unexpected)
        where TType : IEquatable<TType>
    {
        return new Fact<TType>(actual).IsNot(unexpected);
    }

    public static Fact<TType> IsNot<TType>(this Fact<TType> result, TType unexpected)
    {
        var matched = EqualityComparer<TType>.Default.Equals(result.Value, unexpected);
        var actualText = result.Value?.ToString() ?? "null";
        var unexpectedText = unexpected?.ToString() ?? "null";

        return (Fact<TType>)result.Assert(!matched
            ? new AssertPassed($"Value '{actualText}' did not match unexpected value '{unexpectedText}'.")
            : new AssertFailed($"Value '{actualText}' was expected not to equal '{unexpectedText}'."));
    }
}