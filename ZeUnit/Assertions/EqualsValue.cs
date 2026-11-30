using System.Runtime.CompilerServices;

namespace ZeUnit.Assertions;

public static class EqualsValue
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> Is<TType>(this TType actual, TType expected)
        where TType : IEquatable<TType>
    {
        if (EqualityComparer<TType>.Default.Equals(actual, expected))
        {
            return actual is null
                ? Fact<TType>.PassedNull
                : new Fact<TType>(actual, isShared: false, passedCount: 1);
        }

        return FailEquals(actual, expected);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> Is<TType>(this Fact<TType> result, TType expected)
    {
        if (EqualityComparer<TType>.Default.Equals(result.Value, expected))
        {
            return result.RecordPassTyped();
        }

        return FailEqualsOnFact(result, expected);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsNot<TType>(this TType actual, TType unexpected)
        where TType : IEquatable<TType>
    {
        if (!EqualityComparer<TType>.Default.Equals(actual, unexpected))
        {
            return actual is null
                ? Fact<TType>.PassedNull
                : new Fact<TType>(actual, isShared: false, passedCount: 1);
        }

        return FailNotEquals(actual, unexpected);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsNot<TType>(this Fact<TType> result, TType unexpected)
    {
        if (!EqualityComparer<TType>.Default.Equals(result.Value, unexpected))
        {
            return result.RecordPassTyped();
        }

        return FailNotEqualsOnFact(result, unexpected);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TType> FailEquals<TType>(TType actual, TType expected)
    {
        var actualText = actual?.ToString() ?? "null";
        var expectedText = expected?.ToString() ?? "null";
        return (Fact<TType>)new Fact<TType>(actual)
            .Assert(new AssertFailed($"Value '{actualText}' didn't match the expected value '{expectedText}'."));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TType> FailEqualsOnFact<TType>(Fact<TType> result, TType expected)
    {
        var actualText = result.Value?.ToString() ?? "null";
        var expectedText = expected?.ToString() ?? "null";
        return result.RecordFail(new AssertFailed($"Value '{actualText}' didn't match the expected value '{expectedText}'."));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TType> FailNotEquals<TType>(TType actual, TType unexpected)
    {
        var actualText = actual?.ToString() ?? "null";
        var unexpectedText = unexpected?.ToString() ?? "null";
        return (Fact<TType>)new Fact<TType>(actual)
            .Assert(new AssertFailed($"Value '{actualText}' was expected not to equal '{unexpectedText}'."));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TType> FailNotEqualsOnFact<TType>(Fact<TType> result, TType unexpected)
    {
        var actualText = result.Value?.ToString() ?? "null";
        var unexpectedText = unexpected?.ToString() ?? "null";
        return result.RecordFail(new AssertFailed($"Value '{actualText}' was expected not to equal '{unexpectedText}'."));
    }
}
