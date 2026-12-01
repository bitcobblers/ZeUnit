using NUnit.Framework;

namespace Benchmarks.NUnit.LifecycleAndOrderingTests;

public class OrderedReEntrySuite
{
    private int _step;

    [Test] public void Step1() { _step = 1; Assert.That(_step, Is.EqualTo(1)); }
    [Test, DependsOnTest(nameof(Step1))] public void Step2() { _step += 10; Assert.That(_step, Is.EqualTo(11)); }
    [Test, DependsOnTest(nameof(Step2))] public void Step3() { _step += 100; Assert.That(_step, Is.EqualTo(111)); }
    [Test, DependsOnTest(nameof(Step3))] public void Step4() { _step += 1000; Assert.That(_step, Is.EqualTo(1111)); }
    [Test, DependsOnTest(nameof(Step4))] public void Step5() => Assert.That(_step, Is.EqualTo(1111));
}

public class MultiAssertionBatchTests
{
    private static void CheckFive(int offset)
    {
        Assert.Multiple(() =>
        {
            for (var i = 1; i <= 5; i++)
            {
                Assert.That(i + offset, Is.GreaterThan(offset));
            }
        });
    }

    private static void CheckRange(int start, int end)
    {
        Assert.Multiple(() =>
        {
            for (var i = start; i <= end; i++)
            {
                Assert.That(i, Is.InRange(start, end));
            }
        });
    }

    [Test] public void SyncBatch1() => CheckFive(0);
    [Test] public void SyncBatch2() => CheckFive(10);
    [Test] public void SyncBatch3() => CheckFive(20);
    [Test] public void SyncBatch4() => CheckFive(30);
    [Test] public void SyncBatch5() => CheckFive(40);
    [Test] public void SyncBatch6() => CheckFive(50);
    [Test] public void SyncBatch7() => CheckFive(60);
    [Test] public void SyncBatch8() => CheckFive(70);
    [Test] public void SyncBatch9() => CheckFive(80);
    [Test] public void SyncBatch10() => CheckFive(90);

    [Test] public void ObservableBatch1() => CheckRange(1, 5);
    [Test] public void ObservableBatch2() => CheckRange(6, 10);
    [Test] public void ObservableBatch3() => CheckRange(11, 15);
    [Test] public void ObservableBatch4() => CheckRange(16, 20);
    [Test] public void ObservableBatch5() => CheckRange(21, 25);
    [Test] public void ObservableBatch6() => CheckRange(26, 30);
    [Test] public void ObservableBatch7() => CheckRange(31, 35);
}

public class SkippedBenchmarkTests
{
    [Test, Ignore("Mirrored skipped test 1")]
    public void SkippedByAttribute() => Assert.Fail("Should be skipped");

    [Test]
    public void SkippedAtRuntime() => Assert.Ignore("Mirrored skipped test 2");
}
