namespace ZeUnit.Assertions;



public static class EqualsType
{
    public static Fact<TExpected> IsType<TExpected>(this Fact actual)
    {
        var expectedType = typeof(TExpected);
        var actualType = actual.Actual?.GetType();
        var matched = actualType != null && expectedType.Equals(actualType);

        ZeAssert assertion = matched
            ? new AssertPassed($"Type '{actualType!.Name}' matched expected result.")
            : new AssertFailed($"Value '{actualType?.Name ?? "null"}' didn't match the expected value '{expectedType.Name}'.");

        return (Fact<TExpected>)new Fact<TExpected>(matched ? (TExpected)actual.Actual! : default!, actual)
        {
            Duration = actual.Duration
        }.Assert(assertion);
    }

    public static Fact<TExpected> IsType<TExpected>(this object? actual)
    {
        return new Fact(actual).IsType<TExpected>();
    }
}
