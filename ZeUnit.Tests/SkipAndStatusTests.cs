using System.Reactive.Linq;
using System.Reflection;
using ZeUnit.Assertions;

namespace ZeUnit.Tests;

public class SkipAndStatusTests
{
    [Skip("Class-level skip reason")]
    private sealed class ClassSkippedFixture
    {
        internal static bool Executed;

        internal Fact ShouldNeverRun()
        {
            Executed = true;
            return false;
        }
    }

    private sealed class MethodSkippedFixture
    {
        internal static bool Executed;

        [Skip("Method-level skip reason")]
        internal Fact ShouldNotExecute()
        {
            Executed = true;
            return false;
        }
    }

    private sealed class DummyFactory : IZeClassFactory
    {
        public object Get() => throw new InvalidOperationException("Factory should not be invoked for skipped tests.");
        public void Dispose() { }
    }

    public Fact AssertSkippedHasSkippedStatus()
    {
        var fact = Is.Skipped("Reason");
        return (fact.State == ZeStatus.Skipped && fact.First().Status == ZeStatus.Skipped,
            $"Expected Skipped, got {fact.State}");
    }

    public Fact AssertErrorHasErrorStatus()
    {
        var err = new AssertError(new InvalidOperationException("boom"));
        var fact = new Fact().Assert(err);
        return (err.Status == ZeStatus.Error && fact.State == ZeStatus.Error,
            $"Expected Error, got {fact.State}");
    }

    public Fact FactStateRespectsPrecedenceErrorOverFailedOverDeferredOverSkipped()
    {
        var errorOverFailed = new Fact()
            .Assert(new AssertFailed("fail"))
            .Assert(new AssertError(new Exception("err")));

        var failedOverDeferred = new Fact()
            .Assert(new AssertDeferred("def"))
            .Assert(new AssertFailed("fail"));

        var deferredOverSkipped = new Fact()
            .Assert(new AssertSkipped("skip"))
            .Assert(new AssertDeferred("def"));

        var skippedOverPassed = new Fact()
            .Assert(new AssertPassed("ok"))
            .Assert(new AssertSkipped("skip"));

        var ok = errorOverFailed.State == ZeStatus.Error
            && failedOverDeferred.State == ZeStatus.Failed
            && deferredOverSkipped.State == ZeStatus.Deferred
            && skippedOverPassed.State == ZeStatus.Skipped;

        return (ok, "Fact.State precedence did not match Error > Failed > Deferred > Skipped > Passed.");
    }

    public async Task<Fact> ZeRunnerShortCircuitsMethodAndClassSkippedTestsWithoutInvokingBody()
    {
        ClassSkippedFixture.Executed = false;
        MethodSkippedFixture.Executed = false;

        var runners = new DefaultTestRunnerDiscovery().Runners();
        var runner = new ZeRunner(runners);

        var classMethod = typeof(ClassSkippedFixture).GetMethod(
            nameof(ClassSkippedFixture.ShouldNeverRun),
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        var classSkipAttr = typeof(ClassSkippedFixture).GetCustomAttribute<SkipAttribute>()!;
        var classTest = new ZeTest
        {
            Name = "ClassSkipped",
            Class = typeof(ClassSkippedFixture).GetTypeInfo(),
            Method = classMethod,
            Skipped = true,
            SkipReason = classSkipAttr.Reason
        };

        var methodInfo = typeof(MethodSkippedFixture).GetMethod(
            nameof(MethodSkippedFixture.ShouldNotExecute),
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        var methodSkipAttr = methodInfo.GetCustomAttribute<SkipAttribute>()!;
        var methodTest = new ZeTest
        {
            Name = "MethodSkipped",
            Class = typeof(MethodSkippedFixture).GetTypeInfo(),
            Method = methodInfo,
            Skipped = true,
            SkipReason = methodSkipAttr.Reason
        };

        var r1 = await runner.Run(classTest, new DummyFactory()).LastAsync();
        var r2 = await runner.Run(methodTest, new DummyFactory()).LastAsync();

        var passed = !ClassSkippedFixture.Executed
            && !MethodSkippedFixture.Executed
            && r1.Item2.State == ZeStatus.Skipped
            && r2.Item2.State == ZeStatus.Skipped
            && r1.Item2.First().Message == "Class-level skip reason"
            && r2.Item2.First().Message == "Method-level skip reason";

        return (passed, "Skipped tests either executed or reported wrong status/reason.");
    }
}
