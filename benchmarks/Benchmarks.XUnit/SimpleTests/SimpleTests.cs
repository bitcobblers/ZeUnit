using Xunit;

namespace Benchmarks.XUnit.SimpleTests;

public class EqualitySimpleTests
{
    [Fact] public void IntEquality1() { var x = 2 + 2; Assert.IsType<int>(x); Assert.Equal(4, x); }
    [Fact] public void IntEquality2() { var x = 10 - 3; Assert.Equal(7, x); Assert.NotEqual(6, x); }
    [Fact] public void IntEquality3() { var x = 6 * 7; Assert.Equal(42, x); Assert.True(x > 40); }
    [Fact] public void IntEquality4() { var x = 100 / 4; Assert.Equal(25, x); Assert.True(x < 30); }
    [Fact] public void DoubleEquality() { var x = 3.5 + 1.5; Assert.Equal(5.0, x); Assert.InRange(x, 4.0, 6.0); }
    [Fact] public void BoolTrue() => Assert.True(10 > 2);
    [Fact] public void BoolFalse() => Assert.False(2 > 10);
    [Fact] public void NullCheck() => Assert.Null((string?)null);
    [Fact] public void NotNullCheck() { object s = "ZeUnit"; Assert.NotNull(s); Assert.IsType<string>(s); }
    [Fact] public void ImplicitTuple() => Assert.True(8 == 4 + 4, "8 should equal 4 + 4");
}

public class StringSimpleTests
{
    [Fact] public void StartsWithPrefix() => Assert.StartsWith("ZeUnit", "ZeUnit.Framework");
    [Fact] public void EndsWithSuffix() => Assert.EndsWith("Framework", "ZeUnit.Framework");
    [Fact] public void ContainsToken() => Assert.Contains("Unit", "ZeUnit.Framework");
    [Fact] public void MatchesPattern() => Assert.Matches(@"^Bench-\d{4}-\d{2}$", "Bench-2026-01");
    [Fact] public void EmptyOrNullCheck() => Assert.True(string.IsNullOrEmpty(string.Empty));
    [Fact] public void WhiteSpaceCheck() => Assert.True(string.IsNullOrWhiteSpace("   "));
    [Fact] public void EqualityString1() => Assert.Equal("ZeUnit", "Ze" + "Unit");
    [Fact] public void EqualityString2() => Assert.NotEqual("beta", "alpha");
    [Fact] public void CaseInsensitiveContains() => Assert.Contains("zeunit", "ZeUnit", StringComparison.OrdinalIgnoreCase);
    [Fact] public void NonEmptyString() { var s = "benchmark"; Assert.NotNull(s); Assert.Equal("benchmark", s); }
}

public class NumericSimpleTests
{
    [Fact] public void GreaterThan1() => Assert.True(50 > 10);
    [Fact] public void GreaterOrEqual1() => Assert.True(50 >= 50);
    [Fact] public void LessThan1() => Assert.True(12 < 20);
    [Fact] public void LessOrEqual1() => Assert.True(12 <= 12);
    [Fact] public void BetweenLowerBound() => Assert.InRange(0, 0, 100);
    [Fact] public void BetweenUpperBound() => Assert.InRange(100, 0, 100);
    [Fact] public void BetweenMidRange() => Assert.InRange(42, 10, 90);
    [Fact] public void NegativeRange() => Assert.InRange(-5, -10, 0);
    [Fact] public void LongComparison() => Assert.True(10_000L > 9_999L);
    [Fact] public void DecimalComparison() => Assert.InRange(19.99m, 10m, 25m);
}

public class CollectionSimpleTests
{
    private static readonly int[] Numbers = [1, 2, 3, 4, 5];

    [Fact] public void NotEmptyArray() => Assert.NotEmpty(Numbers);
    [Fact] public void EmptyArray() => Assert.Empty(Array.Empty<int>());
    [Fact] public void HasExactCount() => Assert.Equal(5, Numbers.Length);
    [Fact] public void ContainsFirst() => Assert.Contains(1, Numbers);
    [Fact] public void ContainsLast() => Assert.Contains(5, Numbers);
    [Fact] public void SequenceMatches() => Assert.Equal([1, 2, 3, 4, 5], Numbers);
    [Fact] public void FilteredCount() => Assert.Equal(2, Numbers.Count(n => n > 3));
    [Fact] public void MappedSequence() => Assert.Equal([2, 4, 6, 8, 10], Numbers.Select(n => n * 2));
    [Fact] public void StringCollectionHasItem() => Assert.Contains("green", new[] { "red", "green", "blue" });
    [Fact] public void DictionaryCount() => Assert.Equal(2, new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }.Count);
}

public class DomainSimpleTests
{
    [Fact] public void CalculatorDefaultsZero() => Assert.Equal(0d, new Benchmarks.Shared.Calculator().Value);
    [Fact] public void AddOperationEmpty() => Assert.Equal(0d, new Benchmarks.Shared.AddOperation().Apply(0d, []));
    [Fact] public void AddOperationMultiple() => Assert.Equal(11d, new Benchmarks.Shared.AddOperation().Apply(5d, [1d, 2d, 3d]));
    [Fact] public void SubtractOperationMultiple() => Assert.Equal(12d, new Benchmarks.Shared.SubtractOperation().Apply(20d, [5d, 3d]));

    [Fact]
    public void CalculatorChain()
    {
        var calc = new Benchmarks.Shared.Calculator()
            .Register(new Benchmarks.Shared.AddOperation())
            .Register(new Benchmarks.Shared.SubtractOperation());
        calc.Apply<Benchmarks.Shared.AddOperation>(10d, 5d);
        calc.Apply<Benchmarks.Shared.SubtractOperation>(3d);
        Assert.Equal(12d, calc.Value);
    }

    [Fact] public void SharedCounterStartsZero() => Assert.Equal(0, new Benchmarks.Shared.SharedCounter().Count);

    [Fact]
    public void SharedCounterIncrements()
    {
        var counter = new Benchmarks.Shared.SharedCounter();
        counter.Increment();
        Assert.Equal(1, counter.Count);
    }

    [Fact] public void PocoDefaultEmpty() => Assert.Equal(string.Empty, new Benchmarks.Shared.SomePocoType().Text);
    [Fact] public void PocoStoresText() => Assert.Equal("hello", new Benchmarks.Shared.SomePocoType { Text = "hello" }.Text);

    [Fact]
    public void UnregisteredOpReturnsNull() =>
        Assert.Null(new Benchmarks.Shared.Calculator().Apply<Benchmarks.Shared.AddOperation>(1d).Value);
}
