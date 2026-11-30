using System.Collections.Concurrent;
using System.Reactive.Linq;

namespace ZeUnit;

/// <summary>
/// Schedules and executes <see cref="ZeTest"/> instances in topological waves based on <see cref="ZeTest.DependsOn"/>.
/// </summary>
public static class ZeDependencyScheduler
{
    public static IObservable<(ZeTest, Fact)> Run(IEnumerable<ZeTest> tests, IEnumerable<ZeTestRunner> runners)
    {
        var testList = tests.ToList();
        var runnerList = runners.ToArray();

        if (testList.Count == 0)
        {
            return Observable.Empty<(ZeTest, Fact)>();
        }

        return Observable.Create<(ZeTest, Fact)>(async (observer, ct) =>
        {
            var observerLock = new Lock();
            var factories = testList
                .Select(t => t.ClassFactory)
                .Where(f => f != null)
                .Cast<IZeClassFactory>()
                .Distinct()
                .ToArray();

            try
            {
                var prereqs = testList.ToDictionary(t => t, _ => new HashSet<ZeTest>());
                var dependents = testList.ToDictionary(t => t, _ => new List<ZeTest>());

                foreach (var test in testList)
                {
                    if (test.DependsOn == null || test.DependsOn.Length == 0)
                    {
                        continue;
                    }

                    foreach (var dep in test.DependsOn)
                    {
                        foreach (var candidate in testList)
                        {
                            if (ReferenceEquals(candidate, test))
                            {
                                continue;
                            }

                            var methodKey = $"{candidate.Class?.FullName}:{candidate.Method?.Name}";
                            if (candidate.Class?.FullName == dep
                                || methodKey == dep
                                || candidate.Name == dep)
                            {
                                if (prereqs[test].Add(candidate))
                                {
                                    dependents[candidate].Add(test);
                                }
                            }
                        }
                    }
                }

                var inDegree = testList.ToDictionary(t => t, t => prereqs[t].Count);
                var processed = new HashSet<ZeTest>();
                var testStates = new ConcurrentDictionary<ZeTest, ZeStatus>();
                var currentWave = testList.Where(t => inDegree[t] == 0).ToList();

                while (currentWave.Count > 0)
                {
                    ct.ThrowIfCancellationRequested();

                    var waveTasks = new List<Task>();
                    foreach (var test in currentWave)
                    {
                        processed.Add(test);

                        var failedPrereq = prereqs[test].FirstOrDefault(p =>
                            testStates.TryGetValue(p, out var st)
                            && st is ZeStatus.Failed or ZeStatus.Error or ZeStatus.Deferred);

                        if (failedPrereq != null)
                        {
                            var deferred = new Fact()
                                .Assert(new AssertDeferred($"Deferred because dependency '{failedPrereq.Name}' did not pass."));
                            testStates[test] = ZeStatus.Deferred;
                            lock (observerLock)
                            {
                                observer.OnNext((test, deferred));
                            }
                            continue;
                        }

                        waveTasks.Add(ExecuteTestAsync(test, runnerList, observer, observerLock, testStates));
                    }

                    await Task.WhenAll(waveTasks).ConfigureAwait(false);

                    var nextWave = new List<ZeTest>();
                    foreach (var completed in currentWave)
                    {
                        foreach (var dependent in dependents[completed])
                        {
                            inDegree[dependent]--;
                            if (inDegree[dependent] == 0)
                            {
                                nextWave.Add(dependent);
                            }
                        }
                    }

                    currentWave = nextWave;
                }

                foreach (var cyclicTest in testList.Where(t => !processed.Contains(t)))
                {
                    var cycleEx = new InvalidOperationException($"Circular dependency detected involving '{cyclicTest.Name}'.");
                    var errorFact = new Fact<Exception>(cycleEx).Assert(new AssertError(cycleEx));
                    testStates[cyclicTest] = ZeStatus.Error;
                    lock (observerLock)
                    {
                        observer.OnNext((cyclicTest, errorFact));
                    }
                }
            }
            finally
            {
                foreach (var factory in factories)
                {
                    factory.Dispose();
                }
            }
        });
    }

    private static Task ExecuteTestAsync(
        ZeTest test,
        IEnumerable<ZeTestRunner> runners,
        IObserver<(ZeTest, Fact)> observer,
        Lock observerLock,
        ConcurrentDictionary<ZeTest, ZeStatus> testStates)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runner = new ZeRunner(runners);

        try
        {
            runner.Run(test, test.ClassFactory!).Subscribe(
                onNext: pair =>
                {
                    testStates.AddOrUpdate(
                        test,
                        pair.Item2.State,
                        (_, existing) => CombineStatus(existing, pair.Item2.State));

                    lock (observerLock)
                    {
                        observer.OnNext(pair);
                    }
                },
                onError: ex =>
                {
                    var errorFact = new Fact<Exception>(ex).Assert(new AssertError(ex));
                    testStates.AddOrUpdate(
                        test,
                        ZeStatus.Error,
                        (_, existing) => CombineStatus(existing, ZeStatus.Error));

                    lock (observerLock)
                    {
                        observer.OnNext((test, errorFact));
                    }

                    tcs.TrySetResult();
                },
                onCompleted: () =>
                {
                    testStates.TryAdd(test, ZeStatus.Passed);
                    tcs.TrySetResult();
                });
        }
        catch (Exception ex)
        {
            var errorFact = new Fact<Exception>(ex).Assert(new AssertError(ex));
            testStates[test] = ZeStatus.Error;
            lock (observerLock)
            {
                observer.OnNext((test, errorFact));
            }
            tcs.TrySetResult();
        }

        return tcs.Task;
    }

    private static ZeStatus CombineStatus(ZeStatus left, ZeStatus right)
    {
        if (left == ZeStatus.Error || right == ZeStatus.Error) return ZeStatus.Error;
        if (left == ZeStatus.Failed || right == ZeStatus.Failed) return ZeStatus.Failed;
        if (left == ZeStatus.Deferred || right == ZeStatus.Deferred) return ZeStatus.Deferred;
        if (left == ZeStatus.Skipped || right == ZeStatus.Skipped) return ZeStatus.Skipped;
        return ZeStatus.Passed;
    }
}
