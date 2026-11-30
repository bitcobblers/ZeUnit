namespace ZeUnit.Assertions;

public static class EqualsEnumerable
{
    public static Fact<IEnumerable<TType>> IsNotEmpty<TType>(this IEnumerable<TType> enumerable)
        => new Fact<IEnumerable<TType>>(enumerable).IsNotEmpty();

    public static Fact<IEnumerable<TType>> IsNotEmpty<TType>(this Fact<IEnumerable<TType>> result)
    {
        var ok = result.Value != null && result.Value.Any();
        return (Fact<IEnumerable<TType>>)result.Assert(ok
            ? new AssertPassed("Enumerable contains items.")
            : new AssertFailed("Enumerable expected to have elements, but none were found."));
    }

    public static Fact<IEnumerable<TType>> IsEmpty<TType>(this IEnumerable<TType> enumerable)
        => new Fact<IEnumerable<TType>>(enumerable).IsEmpty();

    public static Fact<IEnumerable<TType>> IsEmpty<TType>(this Fact<IEnumerable<TType>> result)
    {
        var ok = result.Value != null && !result.Value.Any();
        return (Fact<IEnumerable<TType>>)result.Assert(ok
            ? new AssertPassed("Enumerable is empty.")
            : new AssertFailed("Enumerable was expected to be empty, but contained elements."));
    }

    public static Fact<IEnumerable<TType>> HasCount<TType>(this IEnumerable<TType> enumerable, int expectedCount)
        => new Fact<IEnumerable<TType>>(enumerable).HasCount(expectedCount);

    public static Fact<IEnumerable<TType>> HasCount<TType>(this Fact<IEnumerable<TType>> result, int expectedCount)
    {
        var count = result.Value?.Count() ?? 0;
        return (Fact<IEnumerable<TType>>)result.Assert(result.Value != null && count == expectedCount
            ? new AssertPassed($"Enumerable has expected count {expectedCount}.")
            : new AssertFailed($"Enumerable count was {count}, expected {expectedCount}."));
    }

    public static Fact<IEnumerable<TType>> HasItem<TType>(this IEnumerable<TType> enumerable, TType expected)
        => new Fact<IEnumerable<TType>>(enumerable).HasItem(expected);

    public static Fact<IEnumerable<TType>> HasItem<TType>(this Fact<IEnumerable<TType>> result, TType expected)
    {
        var ok = result.Value != null && result.Value.Contains(expected);
        return (Fact<IEnumerable<TType>>)result.Assert(ok
            ? new AssertPassed($"Enumerable contains '{expected}'.")
            : new AssertFailed($"Enumerable did not contain '{expected}'."));
    }

    public static Fact<IEnumerable<TType>> SequenceIs<TType>(this IEnumerable<TType> enumerable, IEnumerable<TType> expected)
        => new Fact<IEnumerable<TType>>(enumerable).SequenceIs(expected);

    public static Fact<IEnumerable<TType>> SequenceIs<TType>(this Fact<IEnumerable<TType>> result, IEnumerable<TType> expected)
    {
        var ok = result.Value != null && result.Value.SequenceEqual(expected);
        return (Fact<IEnumerable<TType>>)result.Assert(ok
            ? new AssertPassed("Enumerable sequence matched expected items.")
            : new AssertFailed("Enumerable sequence did not match expected items."));
    }
}
