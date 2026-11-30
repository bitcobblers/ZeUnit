using System.Reflection;
using FakeItEasy;
using ZeUnit.Assertions;
using ZeUnit.Composers;
using ZeUnit.FakeItEasy;

namespace ZeUnit.Tests;

public class DisposalAndSingletonContainerTests
{
    private sealed class DisposableComposer : IZeClassComposer, IDisposable
    {
        public bool Disposed { get; private set; }
        public object? Get(Type args) => null;
        public void Dispose() => Disposed = true;
    }

    private sealed class DisposableTestClass : IDisposable
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    private sealed class UnconstructableService
    {
        private UnconstructableService() { }
    }

    private sealed class ThreadSafeCounter
    {
        public Guid Id { get; } = Guid.NewGuid();
    }

    public Fact TransientLifecycleFactoryDisposesInstancesAndComposer()
    {
        var composer = new DisposableComposer();
        var composerFactory = new ComposerClassFactory(typeof(DisposableTestClass)) { composer };
        var factory = new TransientLifecycleFactory(typeof(DisposableTestClass).GetTypeInfo(), composerFactory);

        var instance = (DisposableTestClass)factory.Get();
        factory.Dispose();

        return (instance.Disposed && composer.Disposed,
            $"instanceDisposed={instance.Disposed}, composerDisposed={composer.Disposed}");
    }

    public Fact OnlyAttributeThrowsInsteadOfCachingExceptionInSingletonContainer()
    {
        ZeSingletonContainer.Reset();
        var attr = new OnlyAttribute(typeof(UnconstructableService));

        var fact = Is<MissingMethodException>.Thrown(() =>
        {
            _ = new SingletonComposer<OnlyAttribute>([attr]);
        });

        var notCached = !ZeSingletonContainer.State.ContainsKey(typeof(UnconstructableService));
        ZeSingletonContainer.Reset();

        return (fact.State == ZeStatus.Passed && notCached,
            $"Thrown check={fact.State}, notCached={notCached}");
    }

    public async Task<Fact> ZeSingletonContainerSupportsConcurrentInitializationAndReset()
    {
        ZeSingletonContainer.Reset();
        var attr = new OnlyAttribute(typeof(ThreadSafeCounter));

        var tasks = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
        {
            var composer = new SingletonComposer<OnlyAttribute>([attr]);
            return ((ThreadSafeCounter)composer.Get(typeof(ThreadSafeCounter))!).Id;
        }));

        var ids = await Task.WhenAll(tasks);
        var distinctCount = ids.Distinct().Count();
        ZeSingletonContainer.Reset();
        var cleared = ZeSingletonContainer.State.IsEmpty;

        return (distinctCount == 1 && cleared,
            $"distinctCount={distinctCount}, cleared={cleared}");
    }

    public interface IDualFakeService
    {
        int GetValue();
    }

    private sealed class ReturningFakeAttribute : FakeAttribute<ReturningFakeAttribute, IDualFakeService>
    {
        protected override Fake<IDualFakeService> Build(Fake<IDualFakeService> fake)
        {
            fake.CallsTo(x => x.GetValue()).Returns(7);
            return fake;
        }
    }

    private sealed class ThrowingFakeAttribute : FakeAttribute<ThrowingFakeAttribute, IDualFakeService>
    {
        protected override Fake<IDualFakeService> Build(Fake<IDualFakeService> fake)
        {
            fake.CallsTo(x => x.GetValue()).Throws(new InvalidOperationException("boom"));
            return fake;
        }
    }

    [ReturningFake]
    private sealed class ReturningFakeTarget(Fake<IDualFakeService> fake)
    {
        public int Read() => fake.FakedObject.GetValue();
    }

    [ThrowingFake]
    private sealed class ThrowingFakeTarget(Fake<IDualFakeService> fake)
    {
        public int Read() => fake.FakedObject.GetValue();
    }

    public Fact FakeAttributesAreScopedPerClassAndDoNotCollideGlobally()
    {
        var f1 = new TransientLifecycleFactory(
            typeof(ReturningFakeTarget).GetTypeInfo(),
            new ComposerClassFactory(typeof(ReturningFakeTarget)));
        var f2 = new TransientLifecycleFactory(
            typeof(ThrowingFakeTarget).GetTypeInfo(),
            new ComposerClassFactory(typeof(ThrowingFakeTarget)));

        var t1 = (ReturningFakeTarget)f1.Get();
        var t2 = (ThrowingFakeTarget)f2.Get();

        var valueOk = t1.Read() == 7;
        var throwsOk = Is<InvalidOperationException>.Thrown(() => t2.Read()).State == ZeStatus.Passed;

        return (valueOk && throwsOk, $"valueOk={valueOk}, throwsOk={throwsOk}");
    }
}
