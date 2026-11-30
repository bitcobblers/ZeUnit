using System.Runtime.CompilerServices;

namespace ZeUnit.Assertions;

public static class ComparableAssertions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsGreaterThan<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
    {
        if (actual is not null && actual.CompareTo(threshold) > 0)
        {
            return new Fact<TType>(actual, isShared: false, passedCount: 1);
        }

        return FailComparable(actual, $"Value '{actual}' was expected to be greater than '{threshold}'.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsGreaterThan<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        if (result.Value is not null && result.Value.CompareTo(threshold) > 0)
        {
            return result.RecordPassTyped();
        }

        return result.RecordFail(new AssertFailed($"Value '{result.Value}' was expected to be greater than '{threshold}'."));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsGreaterThanOrEqualTo<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
    {
        if (actual is not null && actual.CompareTo(threshold) >= 0)
        {
            return new Fact<TType>(actual, isShared: false, passedCount: 1);
        }

        return FailComparable(actual, $"Value '{actual}' was expected to be greater than or equal to '{threshold}'.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsGreaterThanOrEqualTo<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        if (result.Value is not null && result.Value.CompareTo(threshold) >= 0)
        {
            return result.RecordPassTyped();
        }

        return result.RecordFail(new AssertFailed($"Value '{result.Value}' was expected to be greater than or equal to '{threshold}'."));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsLessThan<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
    {
        if (actual is not null && actual.CompareTo(threshold) < 0)
        {
            return new Fact<TType>(actual, isShared: false, passedCount: 1);
        }

        return FailComparable(actual, $"Value '{actual}' was expected to be less than '{threshold}'.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsLessThan<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        if (result.Value is not null && result.Value.CompareTo(threshold) < 0)
        {
            return result.RecordPassTyped();
        }

        return result.RecordFail(new AssertFailed($"Value '{result.Value}' was expected to be less than '{threshold}'."));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsLessThanOrEqualTo<TType>(this TType actual, TType threshold)
        where TType : IComparable<TType>
    {
        if (actual is not null && actual.CompareTo(threshold) <= 0)
        {
            return new Fact<TType>(actual, isShared: false, passedCount: 1);
        }

        return FailComparable(actual, $"Value '{actual}' was expected to be less than or equal to '{threshold}'.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsLessThanOrEqualTo<TType>(this Fact<TType> result, TType threshold)
        where TType : IComparable<TType>
    {
        if (result.Value is not null && result.Value.CompareTo(threshold) <= 0)
        {
            return result.RecordPassTyped();
        }

        return result.RecordFail(new AssertFailed($"Value '{result.Value}' was expected to be less than or equal to '{threshold}'."));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsBetween<TType>(this TType actual, TType min, TType max)
        where TType : IComparable<TType>
    {
        if (actual is not null && actual.CompareTo(min) >= 0 && actual.CompareTo(max) <= 0)
        {
            return new Fact<TType>(actual, isShared: false, passedCount: 1);
        }

        return FailComparable(actual, $"Value '{actual}' was expected to be between '{min}' and '{max}'.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<TType> IsBetween<TType>(this Fact<TType> result, TType min, TType max)
        where TType : IComparable<TType>
    {
        if (result.Value is not null && result.Value.CompareTo(min) >= 0 && result.Value.CompareTo(max) <= 0)
        {
            return result.RecordPassTyped();
        }

        return result.RecordFail(new AssertFailed($"Value '{result.Value}' was expected to be between '{min}' and '{max}'."));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<TType> FailComparable<TType>(TType? actual, string message) =>
        (Fact<TType>)new Fact<TType>(actual!).Assert(new AssertFailed(message));
}
