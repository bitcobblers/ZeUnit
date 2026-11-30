using System.Reflection;
using FakeItEasy;
using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Adapter;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Logging;
using ZeUnit.Assertions;
using ZeUnit.Demo.AsyncTests;
using ZeUnit.Demo.EnumerableTests;
using ZeUnit.Demo.ObservableTests;
using ZeUnit.Demo.SimpleTests;
using ZeUnit.TestAdapter;

namespace ZeUnit.Tests;

public class VisualStudioTestAdapterTests
{
    private static string DemoAssemblyPath => typeof(SampleZeTestClass).Assembly.Location;

    private static IFrameworkHandle CreateRecordingHandle(
        List<TestCase> started,
        List<TestResult> results,
        List<(TestCase TestCase, TestOutcome Outcome)> ended)
    {
        var handle = A.Fake<IFrameworkHandle>();
        var sync = new Lock();

        A.CallTo(() => handle.RecordStart(A<TestCase>._))
            .Invokes((TestCase tc) => { lock (sync) started.Add(tc); });
        A.CallTo(() => handle.RecordResult(A<TestResult>._))
            .Invokes((TestResult r) => { lock (sync) results.Add(r); });
        A.CallTo(() => handle.RecordEnd(A<TestCase>._, A<TestOutcome>._))
            .Invokes((TestCase tc, TestOutcome o) => { lock (sync) ended.Add((tc, o)); });

        return handle;
    }

    private static IRunContext CreateFilterRunContext(Func<TestCase, bool> predicate)
    {
        var filter = A.Fake<ITestCaseFilterExpression>();
        A.CallTo(() => filter.MatchTestCase(A<TestCase>._, A<Func<string, object?>>._))
            .ReturnsLazily((TestCase tc, Func<string, object?> _) => predicate(tc));

        var runContext = A.Fake<IRunContext>();
        A.CallTo(() => runContext.GetTestCaseFilter(
                A<IEnumerable<string>>._,
                A<Func<string, TestProperty?>>._))
            .Returns(filter);

        return runContext;
    }

    public Fact TestCaseBuilderLeavesCodeFilePathNullWhenCodeInfoIsMissing()
    {
        var builder = new TestCaseBuilder(DemoAssemblyPath);
        var withoutInfo = builder.Build(new ZeTest { Name = "MissingCodeInfo" });
        var withInfo = builder.Build(new ZeTest
        {
            Name = "WithCodeInfo",
            CodeInfo = new MethodCodeInfo("Sample.cs", 42, "Ns", "Cls", "M", "Fact", [])
        });

        var ok = withoutInfo.CodeFilePath == null
            && withoutInfo.LineNumber == 0
            && withInfo.CodeFilePath == "Sample.cs"
            && withInfo.LineNumber == 42;

        return (ok, $"withoutInfo=({withoutInfo.CodeFilePath},{withoutInfo.LineNumber}), withInfo=({withInfo.CodeFilePath},{withInfo.LineNumber})");
    }

    public Fact AdapterAggregatesMultiFactEnumerableTestIntoSingleStartResultAndEnd()
    {
        var adapter = new VisualStudioZeUnitTestAdapter();
        var started = new List<TestCase>();
        var results = new List<TestResult>();
        var ended = new List<(TestCase, TestOutcome)>();

        var handle = CreateRecordingHandle(started, results, ended);
        var runContext = CreateFilterRunContext(tc =>
            tc.FullyQualifiedName.Contains($"{nameof(EnumerableTests)}::{nameof(EnumerableTests.EnumerableTestRun)}"));

        adapter.RunTests([DemoAssemblyPath], runContext, handle);

        var ok = started.Count == 1
            && results.Count == 1
            && ended.Count == 1
            && results[0].Outcome == TestOutcome.Passed
            && results[0].Messages.Count == 5;

        return (ok, $"started={started.Count}, results={results.Count}, ended={ended.Count}, msgs={results.FirstOrDefault()?.Messages.Count}");
    }

    public Fact AdapterFiltersTestCasesByRunContextFilter()
    {
        var adapter = new VisualStudioZeUnitTestAdapter();
        var started = new List<TestCase>();
        var results = new List<TestResult>();
        var ended = new List<(TestCase, TestOutcome)>();

        var handle = CreateRecordingHandle(started, results, ended);
        var runContext = CreateFilterRunContext(tc =>
            tc.FullyQualifiedName.Contains(nameof(SampleZeTestClass)));

        adapter.RunTests([DemoAssemblyPath], runContext, handle);

        var ok = results.Count == 3
            && results.All(r => r.Outcome == TestOutcome.Passed)
            && results.All(r => r.TestCase.FullyQualifiedName.Contains(nameof(SampleZeTestClass)));

        return (ok, $"Expected 3 filtered SampleZeTestClass results, got {results.Count}");
    }

    public Fact AdapterRecordsSkippedOutcomeAndStartEndForSkippedTests()
    {
        var adapter = new VisualStudioZeUnitTestAdapter();
        var started = new List<TestCase>();
        var results = new List<TestResult>();
        var ended = new List<(TestCase, TestOutcome)>();

        var handle = CreateRecordingHandle(started, results, ended);
        var runContext = CreateFilterRunContext(tc =>
            tc.FullyQualifiedName.Contains(nameof(SkippedTests)));

        adapter.RunTests([DemoAssemblyPath], runContext, handle);

        var ok = started.Count == 2
            && results.Count == 2
            && ended.Count == 2
            && results.All(r => r.Outcome == TestOutcome.Skipped);

        return (ok, $"started={started.Count}, results={results.Count}, outcomes=[{string.Join(", ", results.Select(r => r.Outcome))}]");
    }

    public Fact AdapterPopulatesErrorMessageAndUnwrappedStackTraceOnFailure()
    {
        var buildMethod = typeof(VisualStudioZeUnitTestAdapter).GetMethod(
            "BuildAggregatedResult",
            BindingFlags.Static | BindingFlags.NonPublic)!;

        var testCase = new TestCase("Ns::Cls::Broken", new Uri(ZeUnit.TestAdapter.Constants.ExecutorUri), DemoAssemblyPath);

        Exception captured;
        try
        {
            throw new TargetInvocationException(new InvalidOperationException("inner-failure"));
        }
        catch (Exception ex)
        {
            captured = ex;
        }

        var errorFact = new Fact().Assert(new AssertError(captured));
        var passFact = (Fact)true;

        var aggregated = (TestResult)buildMethod.Invoke(null, [testCase, new Fact[] { passFact, errorFact }])!;

        var ok = aggregated.Outcome == TestOutcome.Failed
            && aggregated.ErrorMessage == "inner-failure"
            && !string.IsNullOrEmpty(aggregated.ErrorStackTrace);

        return (ok, $"outcome={aggregated.Outcome}, errMsg={aggregated.ErrorMessage}, hasStack={!string.IsNullOrEmpty(aggregated.ErrorStackTrace)}");
    }

    public async Task<Fact> AdapterCancelStopsInFlightExecutionWithoutThrowing()
    {
        var adapter = new VisualStudioZeUnitTestAdapter();
        var started = new List<TestCase>();
        var results = new List<TestResult>();
        var ended = new List<(TestCase, TestOutcome)>();

        var handle = CreateRecordingHandle(started, results, ended);
        var runContext = CreateFilterRunContext(tc =>
            tc.FullyQualifiedName.Contains(nameof(AsyncTaskTests)));

        var runTask = Task.Run(() => adapter.RunTests([DemoAssemblyPath], runContext, handle));

        await Task.Delay(50);
        adapter.Cancel();
        await runTask;

        var ok = results.Count == 0;
        return (ok, $"Expected canceled AsyncTaskTests run to produce 0 completed results, got {results.Count}");
    }
}
