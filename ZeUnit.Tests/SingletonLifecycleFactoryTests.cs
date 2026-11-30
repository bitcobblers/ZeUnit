using System.Reactive.Linq;
using System.Reflection;
using ZeUnit.Assertions;
using ZeUnit.Composers;

namespace ZeUnit.Tests;

public class SingletonLifecycleFactoryTests
{
    private sealed class TrackedDependency : IDisposable
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    private sealed class TrackedComposer(TrackedDependency dep) : IZeClassComposer, IDisposable
    {
        public bool Disposed { get; private set; }
        public object? Get(Type args) => args == typeof(TrackedDependency) ? dep : null;
        public void Dispose() => Disposed = true;
    }

    [AttributeUsage(AttributeTargets.Class)]
    private sealed class TrackedComposerAttribute : ZeComposerAttribute<TrackedComposer>;

    private sealed class DisposableSuite : ReEntrySuite, IDisposable
    {
        public int Calls { get; set; }
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    private sealed class ReEntryDiTarget(TrackedDependency dependency) : ReEntrySuite
    {
        public TrackedDependency Dependency { get; } = dependency;
    }

    public Fact ReturnsSameInstanceAcrossCallsAndDisposesOnce()
    {
        var dep = new TrackedDependency();
        var composer = new TrackedComposer(dep);
        var composerFactory = new ComposerClassFactory(typeof(DisposableSuite)) { composer };
        var factory = new SingletonLifecycleFactory(typeof(DisposableSuite).GetTypeInfo(), composerFactory);

        var first = (DisposableSuite)factory.Get();
        first.Calls++;
        var second = (DisposableSuite)factory.Get();

        var sameInstance = ReferenceEquals(first, second) && second.Calls == 1;

        factory.Dispose();
        factory.Dispose();

        return (sameInstance && first.Disposed && composer.Disposed,
            $"same={sameInstance}, suiteDisposed={first.Disposed}, composerDisposed={composer.Disposed}");
    }

    public Fact ResolvesConstructorViaComposerClassFactory()
    {
        var dep = new TrackedDependency();
        var composer = new TrackedComposer(dep);
        var composerFactory = new ComposerClassFactory(typeof(ReEntryDiTarget)) { composer };
        using var factory = new SingletonLifecycleFactory(typeof(ReEntryDiTarget).GetTypeInfo(), composerFactory);

        var instance = (ReEntryDiTarget)factory.Get();
        return (ReferenceEquals(instance.Dependency, dep), "Expected injected TrackedDependency instance.");
    }

    public async Task<Fact> ReEntrySuiteSharesStateAcrossTestsInZeGlobal()
    {
        var results = await ZeGlobal.Unit(new ZeBuilder()
            .With(d => d.FromAssembly(typeof(SampleReEntrySuite).Assembly)
                .Where(t => t == typeof(SampleReEntrySuite))))
            .ToArray()
            .LastAsync();

        var allPassed = results.Length == 2 && results.All(r => r.Item2.State == ZeStatus.Passed);
        return (allPassed, $"Expected 2 passing ReEntrySuite tests, got {results.Length}.");
    }

    public class SampleReEntrySuite : ReEntrySuite
    {
        private int counter;

        public Fact StepOneSetsCounter()
        {
            counter++;
            return counter.Is(1);
        }

        [DependsOn(nameof(StepOneSetsCounter))]
        public Fact StepTwoSeesIncrementedCounter()
        {
            counter++;
            return counter.Is(2);
        }
    }
}
