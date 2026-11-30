using System.Reactive.Linq;
using ZeUnit;
using ZeUnit.Assertions;

namespace Benchmarks.ZeUnit.LifecycleAndOrderingTests;

public class OrderedReEntrySuite : ReEntrySuite
{
    private int _step;

    public Fact Step1() { _step = 1; return _step.Is(1); }

    [DependsOn(nameof(Step1))]
    public Fact Step2() { _step += 10; return _step.Is(11); }

    [DependsOn(nameof(Step2))]
    public Fact Step3() { _step += 100; return _step.Is(111); }

    [DependsOn(nameof(Step3))]
    public Fact Step4() { _step += 1000; return _step.Is(1111); }

    [DependsOn(nameof(Step4))]
    public Fact Step5() => _step.Is(1111);
}

public class MultiAssertionBatchTests
{
    private static IEnumerable<Fact> YieldFive(int offset) =>
        Enumerable.Range(1, 5).Select(i => (i + offset).IsGreaterThan(offset));

    public IEnumerable<Fact> SyncBatch1() => YieldFive(0);
    public IEnumerable<Fact> SyncBatch2() => YieldFive(10);
    public IEnumerable<Fact> SyncBatch3() => YieldFive(20);
    public IEnumerable<Fact> SyncBatch4() => YieldFive(30);
    public IEnumerable<Fact> SyncBatch5() => YieldFive(40);
    public IEnumerable<Fact> SyncBatch6() => YieldFive(50);
    public IEnumerable<Fact> SyncBatch7() => YieldFive(60);
    public IEnumerable<Fact> SyncBatch8() => YieldFive(70);
    public IEnumerable<Fact> SyncBatch9() => YieldFive(80);
    public IEnumerable<Fact> SyncBatch10() => YieldFive(90);

    public IObservable<Fact> ObservableBatch1() => Observable.Range(1, 5).Select(i => i.IsBetween(1, 5));
    public IObservable<Fact> ObservableBatch2() => Observable.Range(6, 5).Select(i => i.IsBetween(6, 10));
    public IObservable<Fact> ObservableBatch3() => Observable.Range(11, 5).Select(i => i.IsBetween(11, 15));
    public IObservable<Fact> ObservableBatch4() => Observable.Range(16, 5).Select(i => i.IsBetween(16, 20));
    public IObservable<Fact> ObservableBatch5() => Observable.Range(21, 5).Select(i => i.IsBetween(21, 25));
    public IObservable<Fact> ObservableBatch6() => Observable.Range(26, 5).Select(i => i.IsBetween(26, 30));
    public IObservable<Fact> ObservableBatch7() => Observable.Range(31, 5).Select(i => i.IsBetween(31, 35));
}

public class SkippedBenchmarkTests
{
    [Skip("Mirrored skipped test 1")]
    public Fact SkippedByAttribute() => false;

    public Fact SkippedAtRuntime() => Is.Skipped("Mirrored skipped test 2");
}
