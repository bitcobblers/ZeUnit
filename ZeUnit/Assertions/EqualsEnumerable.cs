using System.Runtime.CompilerServices;

namespace ZeUnit.Assertions;

public static class EqualsEnumerable
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> IsNotEmpty<TType>(this IEnumerable<TType> enumerable) =>
        HasAny(enumerable)
            ? new Fact<IEnumerable<TType>>(enumerable, isShared: false, passedCount: 1)
            : FailEnumerable(enumerable, "Enumerable expected to have elements, but none were found.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> IsNotEmpty<TType>(this Fact<IEnumerable<TType>> result) =>
        HasAny(result.Value)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed("Enumerable expected to have elements, but none were found."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> IsEmpty<TType>(this IEnumerable<TType> enumerable) =>
        enumerable != null && !HasAny(enumerable)
            ? new Fact<IEnumerable<TType>>(enumerable, isShared: false, passedCount: 1)
            : FailEnumerable(enumerable!, "Enumerable was expected to be empty, but contained elements.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> IsEmpty<TType>(this Fact<IEnumerable<TType>> result) =>
        result.Value != null && !HasAny(result.Value)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed("Enumerable was expected to be empty, but contained elements."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> HasCount<TType>(this IEnumerable<TType> enumerable, int expectedCount) =>
        TryGetCount(enumerable, out var count) && count == expectedCount
            ? new Fact<IEnumerable<TType>>(enumerable, isShared: false, passedCount: 1)
            : FailEnumerable(enumerable, $"Enumerable count was {count}, expected {expectedCount}.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> HasCount<TType>(this Fact<IEnumerable<TType>> result, int expectedCount) =>
        TryGetCount(result.Value, out var count) && count == expectedCount
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"Enumerable count was {count}, expected {expectedCount}."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> HasItem<TType>(this IEnumerable<TType> enumerable, TType expected) =>
        ContainsFast(enumerable, expected)
            ? new Fact<IEnumerable<TType>>(enumerable, isShared: false, passedCount: 1)
            : FailEnumerable(enumerable, $"Enumerable did not contain '{expected}'.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> HasItem<TType>(this Fact<IEnumerable<TType>> result, TType expected) =>
        ContainsFast(result.Value, expected)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"Enumerable did not contain '{expected}'."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> SequenceIs<TType>(this IEnumerable<TType> enumerable, IEnumerable<TType> expected) =>
        SequenceEqualFast(enumerable, expected)
            ? new Fact<IEnumerable<TType>>(enumerable, isShared: false, passedCount: 1)
            : FailEnumerable(enumerable, "Enumerable sequence did not match expected items.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<IEnumerable<TType>> SequenceIs<TType>(this Fact<IEnumerable<TType>> result, IEnumerable<TType> expected) =>
        SequenceEqualFast(result.Value, expected)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed("Enumerable sequence did not match expected items."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HasAny<TType>(IEnumerable<TType>? enumerable)
    {
        if (enumerable is null)
        {
            return false;
        }

        if (enumerable is TType[] array)
        {
            return array.Length > 0;
        }

        if (enumerable is ICollection<TType> collection)
        {
            return collection.Count > 0;
        }

        if (enumerable is IReadOnlyCollection<TType> readOnlyCollection)
        {
            return readOnlyCollection.Count > 0;
        }

        return enumerable.Any();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TryGetCount<TType>(IEnumerable<TType>? enumerable, out int count)
    {
        if (enumerable is null)
        {
            count = 0;
            return false;
        }

        if (enumerable is TType[] array)
        {
            count = array.Length;
            return true;
        }

        if (enumerable is ICollection<TType> collection)
        {
            count = collection.Count;
            return true;
        }

        if (enumerable is IReadOnlyCollection<TType> readOnlyCollection)
        {
            count = readOnlyCollection.Count;
            return true;
        }

        count = enumerable.Count();
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool ContainsFast<TType>(IEnumerable<TType>? enumerable, TType expected)
    {
        if (enumerable is null)
        {
            return false;
        }

        if (enumerable is TType[] array)
        {
            return Array.IndexOf(array, expected) >= 0;
        }

        if (enumerable is ICollection<TType> collection)
        {
            return collection.Contains(expected);
        }

        return enumerable.Contains(expected);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SequenceEqualFast<TType>(IEnumerable<TType>? actual, IEnumerable<TType> expected)
    {
        if (actual is null)
        {
            return false;
        }

        if (actual is TType[] actualArray && expected is TType[] expectedArray)
        {
            if (actualArray.Length != expectedArray.Length)
            {
                return false;
            }

            return actualArray.AsSpan().SequenceEqual(expectedArray.AsSpan());
        }

        if (actual is IReadOnlyList<TType> actualList && expected is IReadOnlyList<TType> expectedList)
        {
            if (actualList.Count != expectedList.Count)
            {
                return false;
            }

            var comparer = EqualityComparer<TType>.Default;
            for (var i = 0; i < actualList.Count; i++)
            {
                if (!comparer.Equals(actualList[i], expectedList[i]))
                {
                    return false;
                }
            }

            return true;
        }

        return actual.SequenceEqual(expected);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<IEnumerable<TType>> FailEnumerable<TType>(IEnumerable<TType> actual, string message) =>
        (Fact<IEnumerable<TType>>)new Fact<IEnumerable<TType>>(actual).Assert(new AssertFailed(message));
}
