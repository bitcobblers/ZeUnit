using System.Reactive.Linq;
using System.Reflection;
using ZeUnit.Assertions;

namespace ZeUnit.Tests;

public class DependencySchedulingTests
{
    private sealed class ClassA
    {
        internal Fact StepA()
        {
            OrderLog.Add("A");
            return true;
        }
    }

    [DependsOn(typeof(ClassA))]
    private sealed class ClassB
    {
        internal Fact StepB()
        {
            OrderLog.Add("B");
            return true;
        }
    }

    private sealed class ClassC : IDependsOn<ClassB>
    {
        internal Fact StepC()
        {
            OrderLog.Add("C");
            return true;
        }
    }

    private sealed class FailingUpstream
    {
        internal Fact Fail() => false;
    }

    private sealed class DownstreamAfterFailure
    {
        internal static bool Ran;

        internal Fact ShouldDefer()
        {
            Ran = true;
            return true;
        }
    }

    private sealed class CycleA
    {
        internal Fact Run() => true;
    }

    private sealed class CycleB
    {
        internal Fact Run() => true;
    }

    private sealed class SimpleFactory(Type type) : IZeClassFactory
    {
        public object Get() => Activator.CreateInstance(type)!;
        public void Dispose() { }
    }

    private static readonly List<string> OrderLog = new();

    public async Task<Fact> ExecutesClassAndInterfaceDependenciesInTopologicalOrder()
    {
        OrderLog.Clear();
        var runners = new DefaultTestRunnerDiscovery().Runners();

        var testC = new ZeTest
        {
            Name = "C",
            Class = typeof(ClassC).GetTypeInfo(),
            ClassFactory = new SimpleFactory(typeof(ClassC)),
            Method = typeof(ClassC).GetMethod(nameof(ClassC.StepC), BindingFlags.Instance | BindingFlags.NonPublic)!,
            DependsOn = [typeof(ClassB).FullName!]
        };
        var testB = new ZeTest
        {
            Name = "B",
            Class = typeof(ClassB).GetTypeInfo(),
            ClassFactory = new SimpleFactory(typeof(ClassB)),
            Method = typeof(ClassB).GetMethod(nameof(ClassB.StepB), BindingFlags.Instance | BindingFlags.NonPublic)!,
            DependsOn = [typeof(ClassA).FullName!]
        };
        var testA = new ZeTest
        {
            Name = "A",
            Class = typeof(ClassA).GetTypeInfo(),
            ClassFactory = new SimpleFactory(typeof(ClassA)),
            Method = typeof(ClassA).GetMethod(nameof(ClassA.StepA), BindingFlags.Instance | BindingFlags.NonPublic)!,
            DependsOn = []
        };

        var results = await ZeDependencyScheduler.Run([testC, testB, testA], runners).ToArray().LastAsync();

        var ok = results.Length == 3
            && results.All(r => r.Item2.State == ZeStatus.Passed)
            && OrderLog.SequenceEqual(["A", "B", "C"]);

        return (ok, $"Order: [{string.Join(", ", OrderLog)}], count={results.Length}");
    }

    public async Task<Fact> DefersDownstreamTestsWhenUpstreamFails()
    {
        DownstreamAfterFailure.Ran = false;
        var runners = new DefaultTestRunnerDiscovery().Runners();

        var upstream = new ZeTest
        {
            Name = "Fail",
            Class = typeof(FailingUpstream).GetTypeInfo(),
            ClassFactory = new SimpleFactory(typeof(FailingUpstream)),
            Method = typeof(FailingUpstream).GetMethod(nameof(FailingUpstream.Fail), BindingFlags.Instance | BindingFlags.NonPublic)!,
            DependsOn = []
        };
        var downstream = new ZeTest
        {
            Name = "ShouldDefer",
            Class = typeof(DownstreamAfterFailure).GetTypeInfo(),
            ClassFactory = new SimpleFactory(typeof(DownstreamAfterFailure)),
            Method = typeof(DownstreamAfterFailure).GetMethod(nameof(DownstreamAfterFailure.ShouldDefer), BindingFlags.Instance | BindingFlags.NonPublic)!,
            DependsOn = [typeof(FailingUpstream).FullName!]
        };

        var results = await ZeDependencyScheduler.Run([downstream, upstream], runners).ToArray().LastAsync();
        var deferredResult = results.Single(r => r.Item1 == downstream).Item2;

        return (!DownstreamAfterFailure.Ran && deferredResult.State == ZeStatus.Deferred,
            $"Ran={DownstreamAfterFailure.Ran}, state={deferredResult.State}");
    }

    public async Task<Fact> EmitsErrorForCircularDependencies()
    {
        var runners = new DefaultTestRunnerDiscovery().Runners();

        var a = new ZeTest
        {
            Name = "CycleA",
            Class = typeof(CycleA).GetTypeInfo(),
            ClassFactory = new SimpleFactory(typeof(CycleA)),
            Method = typeof(CycleA).GetMethod(nameof(CycleA.Run), BindingFlags.Instance | BindingFlags.NonPublic)!,
            DependsOn = [typeof(CycleB).FullName!]
        };
        var b = new ZeTest
        {
            Name = "CycleB",
            Class = typeof(CycleB).GetTypeInfo(),
            ClassFactory = new SimpleFactory(typeof(CycleB)),
            Method = typeof(CycleB).GetMethod(nameof(CycleB.Run), BindingFlags.Instance | BindingFlags.NonPublic)!,
            DependsOn = [typeof(CycleA).FullName!]
        };

        var results = await ZeDependencyScheduler.Run([a, b], runners).ToArray().LastAsync();

        var allErrors = results.Length == 2 && results.All(r => r.Item2.State == ZeStatus.Error);
        return (allErrors, $"Expected 2 Error facts for circular dependency, got {results.Length}.");
    }
}
