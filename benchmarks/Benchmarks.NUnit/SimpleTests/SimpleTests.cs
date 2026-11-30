using NUnit.Framework;

namespace Benchmarks.NUnit.SimpleTests;

public class EqualitySimpleTests
{
    [Test] public void IntEquality1() { var x = 2 + 2; Assert.That(x, Is.TypeOf<int>()); Assert.That(x, Is.EqualTo(4)); }
    [Test] public void IntEquality2() { var x = 10 - 3; Assert.That(x, Is.EqualTo(7)); Assert.That(x, Is.Not.EqualTo(6)); }
    [Test] public void IntEquality3() { var x = 6 * 7; Assert.That(x, Is.EqualTo(42)); Assert.That(x, Is.GreaterThan(40)); }
    [Test] public void IntEquality4() { var x = 100 / 4; Assert.That(x, Is.EqualTo(25)); Assert.That(x, Is.LessThan(30)); }
    [Test] public void DoubleEquality() { var x = 3.5 + 1.5; Assert.That(x, Is.EqualTo(5.0)); Assert.That(x, Is.InRange(4.0, 6.0)); }
    [Test] public void BoolTrue() => Assert.That(10 > 2, Is.True);
    [Test] public void BoolFalse() => Assert.That(2 > 10, Is.False);
    [Test] public void NullCheck() => Assert.That((string?)null, Is.Null);
    [Test] public void NotNullCheck() { object s = "ZeUnit"; Assert.That(s, Is.Not.Null); Assert.That(s, Is.TypeOf<string>()); }
    [Test] public void ImplicitTuple() => Assert.That(8 == 4 + 4, Is.True, "8 should equal 4 + 4");
}

public class StringSimpleTests
{
    [Test] public void StartsWithPrefix() => Assert.That("ZeUnit.Framework", Does.StartWith("ZeUnit"));
    [Test] public void EndsWithSuffix() => Assert.That("ZeUnit.Framework", Does.EndWith("Framework"));
    [Test] public void ContainsToken() => Assert.That("ZeUnit.Framework", Does.Contain("Unit"));
    [Test] public void MatchesPattern() => Assert.That("Bench-2026-01", Does.Match(@"^Bench-\d{4}-\d{2}$"));
    [Test] public void EmptyOrNullCheck() => Assert.That(string.Empty, Is.Null.Or.Empty);
    [Test] public void WhiteSpaceCheck() => Assert.That(string.IsNullOrWhiteSpace("   "), Is.True);
    [Test] public void EqualityString1() => Assert.That("Ze" + "Unit", Is.EqualTo("ZeUnit"));
    [Test] public void EqualityString2() => Assert.That("alpha", Is.Not.EqualTo("beta"));
    [Test] public void CaseInsensitiveContains() => Assert.That("ZeUnit", Does.Contain("zeunit").IgnoreCase);
    [Test] public void NonEmptyString() { var s = "benchmark"; Assert.That(s, Is.Not.Null); Assert.That(s, Is.EqualTo("benchmark")); }
}

public class NumericSimpleTests
{
    [Test] public void GreaterThan1() => Assert.That(50, Is.GreaterThan(10));
    [Test] public void GreaterOrEqual1() => Assert.That(50, Is.GreaterThanOrEqualTo(50));
    [Test] public void LessThan1() => Assert.That(12, Is.LessThan(20));
    [Test] public void LessOrEqual1() => Assert.That(12, Is.LessThanOrEqualTo(12));
    [Test] public void BetweenLowerBound() => Assert.That(0, Is.InRange(0, 100));
    [Test] public void BetweenUpperBound() => Assert.That(100, Is.InRange(0, 100));
    [Test] public void BetweenMidRange() => Assert.That(42, Is.InRange(10, 90));
    [Test] public void NegativeRange() => Assert.That(-5, Is.InRange(-10, 0));
    [Test] public void LongComparison() => Assert.That(10_000L, Is.GreaterThan(9_999L));
    [Test] public void DecimalComparison() => Assert.That(19.99m, Is.InRange(10m, 25m));
}

public class CollectionSimpleTests
{
    private static readonly int[] Numbers = [1, 2, 3, 4, 5];

    [Test] public void NotEmptyArray() => Assert.That(Numbers, Is.Not.Empty);
    [Test] public void EmptyArray() => Assert.That(Array.Empty<int>(), Is.Empty);
    [Test] public void HasExactCount() => Assert.That(Numbers, Has.Length.EqualTo(5));
    [Test] public void ContainsFirst() => Assert.That(Numbers, Does.Contain(1));
    [Test] public void ContainsLast() => Assert.That(Numbers, Does.Contain(5));
    [Test] public void SequenceMatches() => Assert.That(Numbers, Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
    [Test] public void FilteredCount() => Assert.That(Numbers.Where(n => n > 3), Has.Exactly(2).Items);
    [Test] public void MappedSequence() => Assert.That(Numbers.Select(n => n * 2), Is.EqualTo(new[] { 2, 4, 6, 8, 10 }));
    [Test] public void StringCollectionHasItem() => Assert.That(new[] { "red", "green", "blue" }, Does.Contain("green"));
    [Test] public void DictionaryCount() => Assert.That(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }, Has.Count.EqualTo(2));
}

public class DomainSimpleTests
{
    [Test] public void CalculatorDefaultsZero() => Assert.That(new Benchmarks.Shared.Calculator().Value, Is.EqualTo(0d));
    [Test] public void AddOperationEmpty() => Assert.That(new Benchmarks.Shared.AddOperation().Apply(0d, []), Is.EqualTo(0d));
    [Test] public void AddOperationMultiple() => Assert.That(new Benchmarks.Shared.AddOperation().Apply(5d, [1d, 2d, 3d]), Is.EqualTo(11d));
    [Test] public void SubtractOperationMultiple() => Assert.That(new Benchmarks.Shared.SubtractOperation().Apply(20d, [5d, 3d]), Is.EqualTo(12d));

    [Test]
    public void CalculatorChain()
    {
        var calc = new Benchmarks.Shared.Calculator()
            .Register(new Benchmarks.Shared.AddOperation())
            .Register(new Benchmarks.Shared.SubtractOperation());
        calc.Apply<Benchmarks.Shared.AddOperation>(10d, 5d);
        calc.Apply<Benchmarks.Shared.SubtractOperation>(3d);
        Assert.That(calc.Value, Is.EqualTo(12d));
    }

    [Test] public void SharedCounterStartsZero() => Assert.That(new Benchmarks.Shared.SharedCounter().Count, Is.EqualTo(0));

    [Test]
    public void SharedCounterIncrements()
    {
        var counter = new Benchmarks.Shared.SharedCounter();
        counter.Increment();
        Assert.That(counter.Count, Is.EqualTo(1));
    }

    [Test] public void PocoDefaultEmpty() => Assert.That(new Benchmarks.Shared.SomePocoType().Text, Is.EqualTo(string.Empty));
    [Test] public void PocoStoresText() => Assert.That(new Benchmarks.Shared.SomePocoType { Text = "hello" }.Text, Is.EqualTo("hello"));

    [Test]
    public void UnregisteredOpReturnsNull() =>
        Assert.That(new Benchmarks.Shared.Calculator().Apply<Benchmarks.Shared.AddOperation>(1d).Value, Is.Null);
}
