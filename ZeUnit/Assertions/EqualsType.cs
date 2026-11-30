using System.Runtime.CompilerServices;

namespace ZeUnit.Assertions;

public static class EqualsType
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TExpected> IsType<TExpected>(this Fact actual)
    {
        var raw = actual.Actual;
        if (raw is not null && raw.GetType() == typeof(TExpected))
        {
            if (actual is Fact<TExpected> same)
            {
                return same.RecordPassTyped();
            }

            if (!actual.HasCustomAssertions)
            {
                return new Fact<TExpected>((TExpected)raw, isShared: false, passedCount: actual.PassedCount + 1)
                {
                    Duration = actual.Duration
                };
            }

            return new Fact<TExpected>((TExpected)raw, actual).RecordPassTyped();
        }

        return FailType<TExpected>(actual);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TExpected> IsType<TExpected>(this object? actual)
    {
        if (actual is not null && actual.GetType() == typeof(TExpected))
        {
            return new Fact<TExpected>((TExpected)actual, isShared: false, passedCount: 1);
        }

        return FailTypeObject<TExpected>(actual);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TExpected> FailType<TExpected>(Fact actual)
    {
        var actualType = actual.Actual?.GetType();
        return new Fact<TExpected>(default!, actual)
            .RecordFail(new AssertFailed($"Value '{actualType?.Name ?? "null"}' didn't match the expected value '{typeof(TExpected).Name}'."));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TExpected> FailTypeObject<TExpected>(object? actual)
    {
        var actualType = actual?.GetType();
        return (Fact<TExpected>)new Fact<TExpected>(default!)
            .Assert(new AssertFailed($"Value '{actualType?.Name ?? "null"}' didn't match the expected value '{typeof(TExpected).Name}'."));
    }
}
