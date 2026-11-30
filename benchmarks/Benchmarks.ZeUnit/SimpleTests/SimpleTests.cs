using ZeUnit;
using ZeUnit.Assertions;

namespace Benchmarks.ZeUnit.SimpleTests;

public class EqualitySimpleTests
{
    public Fact IntEquality1() => (2 + 2).Is(4).IsType<int>();
    public Fact IntEquality2() => (10 - 3).Is(7).IsNot(6);
    public Fact IntEquality3() => (6 * 7).Is(42).IsGreaterThan(40);
    public Fact IntEquality4() => (100 / 4).Is(25).IsLessThan(30);
    public Fact DoubleEquality() => (3.5 + 1.5).Is(5.0).IsBetween(4.0, 6.0);
    public Fact BoolTrue() => (10 > 2).True();
    public Fact BoolFalse() => (2 > 10).False();
    public Fact NullCheck() => ((string?)null).IsNull();
    public Fact NotNullCheck() => "ZeUnit".IsNotNull().IsType<string>();
    public Fact ImplicitTuple() => (8 == 4 + 4, "8 should equal 4 + 4");
}

public class StringSimpleTests
{
    public Fact StartsWithPrefix() => "ZeUnit.Framework".StartsWithText("ZeUnit");
    public Fact EndsWithSuffix() => "ZeUnit.Framework".EndsWithText("Framework");
    public Fact ContainsToken() => "ZeUnit.Framework".ContainsText("Unit");
    public Fact MatchesPattern() => "Bench-2026-01".MatchesRegex(@"^Bench-\d{4}-\d{2}$");
    public Fact EmptyOrNullCheck() => string.Empty.IsEmptyOrNull();
    public Fact WhiteSpaceCheck() => "   ".IsWhiteSpaceOrNull();
    public Fact EqualityString1() => ("Ze" + "Unit").Is("ZeUnit");
    public Fact EqualityString2() => "alpha".IsNot("beta");
    public Fact CaseInsensitiveContains() => "ZeUnit".ContainsText("zeunit", StringComparison.OrdinalIgnoreCase);
    public Fact NonEmptyString() => "benchmark".IsNotNull().Is("benchmark");
}

public class NumericSimpleTests
{
    public Fact GreaterThan1() => 50.IsGreaterThan(10);
    public Fact GreaterOrEqual1() => 50.IsGreaterThanOrEqualTo(50);
    public Fact LessThan1() => 12.IsLessThan(20);
    public Fact LessOrEqual1() => 12.IsLessThanOrEqualTo(12);
    public Fact BetweenLowerBound() => 0.IsBetween(0, 100);
    public Fact BetweenUpperBound() => 100.IsBetween(0, 100);
    public Fact BetweenMidRange() => 42.IsBetween(10, 90);
    public Fact NegativeRange() => (-5).IsBetween(-10, 0);
    public Fact LongComparison() => 10_000L.IsGreaterThan(9_999L);
    public Fact DecimalComparison() => 19.99m.IsBetween(10m, 25m);
}

public class CollectionSimpleTests
{
    private static readonly int[] Numbers = [1, 2, 3, 4, 5];

    public Fact NotEmptyArray() => Numbers.IsNotEmpty();
    public Fact EmptyArray() => Array.Empty<int>().IsEmpty();
    public Fact HasExactCount() => Numbers.HasCount(5);
    public Fact ContainsFirst() => Numbers.HasItem(1);
    public Fact ContainsLast() => Numbers.HasItem(5);
    public Fact SequenceMatches() => Numbers.SequenceIs([1, 2, 3, 4, 5]);
    public Fact FilteredCount() => Numbers.Where(n => n > 3).HasCount(2);
    public Fact MappedSequence() => Numbers.Select(n => n * 2).SequenceIs([2, 4, 6, 8, 10]);
    public Fact StringCollectionHasItem() => new[] { "red", "green", "blue" }.HasItem("green");
    public Fact DictionaryCount() => new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }.HasCount(2);
}

public class DomainSimpleTests
{
    public Fact CalculatorDefaultsZero() => new Benchmarks.Shared.Calculator().Value!.Value.Is(0d);
    public Fact AddOperationEmpty() => new Benchmarks.Shared.AddOperation().Apply(0d, [])!.Value.Is(0d);
    public Fact AddOperationMultiple() => new Benchmarks.Shared.AddOperation().Apply(5d, [1d, 2d, 3d])!.Value.Is(11d);
    public Fact SubtractOperationMultiple() => new Benchmarks.Shared.SubtractOperation().Apply(20d, [5d, 3d])!.Value.Is(12d);
    public Fact CalculatorChain()
    {
        var calc = new Benchmarks.Shared.Calculator()
            .Register(new Benchmarks.Shared.AddOperation())
            .Register(new Benchmarks.Shared.SubtractOperation());
        calc.Apply<Benchmarks.Shared.AddOperation>(10d, 5d);
        calc.Apply<Benchmarks.Shared.SubtractOperation>(3d);
        return calc.Value!.Value.Is(12d);
    }

    public Fact SharedCounterStartsZero() => new Benchmarks.Shared.SharedCounter().Count.Is(0);
    public Fact SharedCounterIncrements()
    {
        var counter = new Benchmarks.Shared.SharedCounter();
        counter.Increment();
        return counter.Count.Is(1);
    }

    public Fact PocoDefaultEmpty() => new Benchmarks.Shared.SomePocoType().Text.Is(string.Empty);
    public Fact PocoStoresText() => new Benchmarks.Shared.SomePocoType { Text = "hello" }.Text.Is("hello");
    public Fact UnregisteredOpReturnsNull() =>
        new Benchmarks.Shared.Calculator().Apply<Benchmarks.Shared.AddOperation>(1d).Value.IsNull();
}
