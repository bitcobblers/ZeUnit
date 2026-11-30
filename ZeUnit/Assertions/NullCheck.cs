using System.Runtime.CompilerServices;

namespace ZeUnit.Assertions;

public static class NullCheck
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsNull<TType>(this TType actual) =>
        actual is null
            ? Fact<TType>.PassedNull
            : FailExpectedNull(actual);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsNull<TType>(this Fact<TType> actual) =>
        actual.Actual is null
            ? actual.RecordPassTyped()
            : actual.RecordFail(new AssertFailed("The value is not 'null' but should be."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact IsNull(this Fact actual) =>
        actual.Actual is null
            ? actual.RecordPass()
            : actual.Assert(new AssertFailed("The value is not 'null' but should be."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsNotNull<TType>(this TType actual) =>
        actual is not null
            ? new Fact<TType>(actual, isShared: false, passedCount: 1)
            : FailExpectedNotNull<TType>();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsNotNull<TType>(this Fact<TType> actual) =>
        actual.Actual is not null
            ? actual.RecordPassTyped()
            : actual.RecordFail(new AssertFailed("The value is 'null' but should not be."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact IsNotNull(this Fact actual) =>
        actual.Actual is not null
            ? actual.RecordPass()
            : actual.Assert(new AssertFailed("The value is 'null' but should not be."));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TType> FailExpectedNull<TType>(TType actual) =>
        (Fact<TType>)new Fact<TType>(actual).Assert(new AssertFailed("The value is not 'null' but should be."));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TType> FailExpectedNotNull<TType>() =>
        (Fact<TType>)new Fact<TType>(default!).Assert(new AssertFailed("The value is 'null' but should not be."));
}
