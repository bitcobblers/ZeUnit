using System.Runtime.CompilerServices;

namespace ZeUnit.Assertions;

public static class TrueFalseCondition
{
    private static readonly Fact<bool> PassedTrue = new(true, isShared: true, passedCount: 1);
    private static readonly Fact<bool> PassedFalse = new(false, isShared: true, passedCount: 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<bool> True(this bool result, string? message = null)
    {
        if (result)
        {
            return message is null
                ? PassedTrue
                : (Fact<bool>)new Fact<bool>(true).Assert(new AssertPassed(message));
        }

        return FailBool(actual: false, message ?? "Expected 'true' but got 'false'");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<bool> True(this Fact<bool> result, string? message = null)
    {
        if (result.Value)
        {
            return message is null
                ? result.RecordPassTyped()
                : (Fact<bool>)result.Assert(new AssertPassed(message));
        }

        return result.RecordFail(new AssertFailed(message ?? "Expected 'true' but got 'false'"));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<bool> False(this bool result, string? message = null)
    {
        if (!result)
        {
            return message is null
                ? PassedFalse
                : (Fact<bool>)new Fact<bool>(false).Assert(new AssertPassed(message));
        }

        return FailBool(actual: true, message ?? "Expected 'false' but got 'true'");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<bool> False(this Fact<bool> result, string? message = null)
    {
        if (!result.Value)
        {
            return message is null
                ? result.RecordPassTyped()
                : (Fact<bool>)result.Assert(new AssertPassed(message));
        }

        return result.RecordFail(new AssertFailed(message ?? "Expected 'false' but got 'true'"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<bool> FailBool(bool actual, string message) =>
        (Fact<bool>)new Fact<bool>(actual).Assert(new AssertFailed(message));
}
