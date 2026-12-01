using System.Reflection;
using Xunit;
using Xunit.Sdk;
using Xunit.v3;

namespace Benchmarks.XUnit.LifecycleAndOrderingTests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class TestPriorityAttribute(int priority) : Attribute
{
    public int Priority { get; } = priority;
}

public sealed class PriorityOrderer : ITestMethodOrderer
{
    public IReadOnlyCollection<TTestMethod> OrderTestMethods<TTestMethod>(IReadOnlyCollection<TTestMethod> testMethods)
        where TTestMethod : ITestMethod
    {
        return testMethods.OrderBy(tm =>
        {
            var method = (tm as IXunitTestMethod)?.Method;
            var attr = method?.GetCustomAttribute<TestPriorityAttribute>();
            return attr?.Priority ?? 0;
        }).ToList();
    }
}

public sealed class OrderedCounterState
{
    public int Step;
}

[CollectionDefinition("OrderedReEntry", DisableParallelization = true)]
public sealed class OrderedReEntryCollection;

[Collection("OrderedReEntry")]
[TestMethodOrderer(typeof(PriorityOrderer))]
public class OrderedReEntrySuite(OrderedCounterState state) : IClassFixture<OrderedCounterState>
{
    [Fact, TestPriority(1)] public void Step1() { state.Step = 1; Assert.Equal(1, state.Step); }
    [Fact, TestPriority(2)] public void Step2() { state.Step += 10; Assert.Equal(11, state.Step); }
    [Fact, TestPriority(3)] public void Step3() { state.Step += 100; Assert.Equal(111, state.Step); }
    [Fact, TestPriority(4)] public void Step4() { state.Step += 1000; Assert.Equal(1111, state.Step); }
    [Fact, TestPriority(5)] public void Step5() => Assert.Equal(1111, state.Step);
}

public class MultiAssertionBatchTests
{
    private static void CheckFive(int offset)
    {
        Assert.Multiple(Enumerable.Range(1, 5)
            .Select<int, Action>(i => () => Assert.True(i + offset > offset))
            .ToArray());
    }

    private static void CheckRange(int start, int end)
    {
        Assert.Multiple(Enumerable.Range(start, 5)
            .Select<int, Action>(i => () => Assert.InRange(i, start, end))
            .ToArray());
    }

    [Fact] public void SyncBatch1() => CheckFive(0);
    [Fact] public void SyncBatch2() => CheckFive(10);
    [Fact] public void SyncBatch3() => CheckFive(20);
    [Fact] public void SyncBatch4() => CheckFive(30);
    [Fact] public void SyncBatch5() => CheckFive(40);
    [Fact] public void SyncBatch6() => CheckFive(50);
    [Fact] public void SyncBatch7() => CheckFive(60);
    [Fact] public void SyncBatch8() => CheckFive(70);
    [Fact] public void SyncBatch9() => CheckFive(80);
    [Fact] public void SyncBatch10() => CheckFive(90);

    [Fact] public void ObservableBatch1() => CheckRange(1, 5);
    [Fact] public void ObservableBatch2() => CheckRange(6, 10);
    [Fact] public void ObservableBatch3() => CheckRange(11, 15);
    [Fact] public void ObservableBatch4() => CheckRange(16, 20);
    [Fact] public void ObservableBatch5() => CheckRange(21, 25);
    [Fact] public void ObservableBatch6() => CheckRange(26, 30);
    [Fact] public void ObservableBatch7() => CheckRange(31, 35);
}

public class SkippedBenchmarkTests
{
    [Fact(Skip = "Mirrored skipped test 1")]
    public void SkippedByAttribute() => Assert.Fail("Should be skipped");

    [Fact]
    public void SkippedAtRuntime() => Assert.Skip("Mirrored skipped test 2");
}
