namespace ZeUnit.TestAdapter;

using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Adapter;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Logging;
using System.ComponentModel;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Reflection;

[FileExtension(".dll")]
[FileExtension(".exe")]
[Category("managed")]
[DefaultExecutorUri(Constants.ExecutorUri)]
[ExtensionUri(Constants.ExecutorUri)]
public class VisualStudioZeUnitTestAdapter : ITestDiscoverer, ITestExecutor
{
    private static readonly Dictionary<string, TestProperty> SupportedProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FullyQualifiedName"] = TestCaseProperties.FullyQualifiedName,
        ["DisplayName"] = TestCaseProperties.DisplayName
    };

    private readonly ZeTestRunnerDiscovery testRunnerDiscovery;
    private readonly Lock cancelLock = new();
    private CancellationTokenSource? runCts;

    public VisualStudioZeUnitTestAdapter()
    {
        testRunnerDiscovery = new DefaultTestRunnerDiscovery();
    }

    public void DiscoverTests(
        IEnumerable<string> sources,
        IDiscoveryContext discoveryContext,
        IMessageLogger logger,
        ITestCaseDiscoverySink discoverySink)
    {
        logger.SendMessage(TestMessageLevel.Informational, "Attempting Discovery");
        foreach (var source in sources)
        {
            var testBuilder = new TestCaseBuilder(source);
            var discovery = new ZeDiscovery(testRunnerDiscovery.SupportedTypes())
                .FromAssembly(source);

            foreach (var test in discovery)
            {
                discoverySink.SendTestCase(testBuilder.Build(test));
            }
        }
    }

    public void RunTests(IEnumerable<TestCase>? tests, IRunContext? runContext, IFrameworkHandle? frameworkHandle)
    {
        if (tests == null || frameworkHandle == null)
        {
            return;
        }

        frameworkHandle.SendMessage(TestMessageLevel.Informational, "Running Tests");
        var filteredTests = FilterTestCases(tests, runContext, frameworkHandle);
        var sources = filteredTests.GroupBy(n => n.Source);
        var runnerList = testRunnerDiscovery.Runners();

        using var cts = new CancellationTokenSource();
        lock (cancelLock)
        {
            runCts = cts;
        }

        try
        {
            foreach (var source in sources)
            {
                cts.Token.ThrowIfCancellationRequested();

                var discovery = new ZeDiscovery(testRunnerDiscovery.SupportedTypes())
                    .FromAssembly(source.Key);

                var testLookup = new Dictionary<ZeTest, TestCase>();
                var matchedZeTests = new List<ZeTest>();

                foreach (var testCase in source)
                {
                    var zeTest = discovery.FirstOrDefault(z => z.Name == testCase.FullyQualifiedName);
                    if (zeTest == null)
                    {
                        frameworkHandle.RecordStart(testCase);
                        var missingResult = new TestResult(testCase)
                        {
                            Duration = TimeSpan.Zero,
                            Outcome = TestOutcome.Skipped
                        };
                        frameworkHandle.RecordResult(missingResult);
                        frameworkHandle.RecordEnd(testCase, missingResult.Outcome);
                        continue;
                    }

                    testLookup[zeTest] = testCase;
                    matchedZeTests.Add(zeTest);
                }

                if (matchedZeTests.Count == 0)
                {
                    continue;
                }

                var recordLock = new Lock();
                ZeDependencyScheduler.Run(
                    matchedZeTests,
                    runnerList,
                    cts.Token,
                    onTestStarting: zeTest =>
                    {
                        lock (recordLock)
                        {
                            frameworkHandle.RecordStart(testLookup[zeTest]);
                        }
                    },
                    onTestCompleted: (zeTest, facts) =>
                    {
                        var testCase = testLookup[zeTest];
                        var result = BuildAggregatedResult(testCase, facts);
                        lock (recordLock)
                        {
                            frameworkHandle.RecordResult(result);
                            frameworkHandle.RecordEnd(testCase, result.Outcome);
                        }
                    })
                    .LastOrDefaultAsync()
                    .ToTask(cts.Token)
                    .GetAwaiter()
                    .GetResult();
            }
        }
        catch (OperationCanceledException)
        {
            frameworkHandle.SendMessage(TestMessageLevel.Informational, "Test run canceled.");
        }
        finally
        {
            lock (cancelLock)
            {
                if (ReferenceEquals(runCts, cts))
                {
                    runCts = null;
                }
            }
        }
    }

    public void RunTests(IEnumerable<string>? sources, IRunContext? runContext, IFrameworkHandle? frameworkHandle)
    {
        if (sources == null || frameworkHandle == null)
        {
            return;
        }

        frameworkHandle.SendMessage(TestMessageLevel.Informational, "Starting Tests");

        var testCases =
            (from source in sources
             let builder = new TestCaseBuilder(source)
             let discoverer = new ZeDiscovery(testRunnerDiscovery.SupportedTypes()).FromAssembly(source)
             from test in discoverer
             select builder.Build(test))
            .ToArray();

        RunTests(testCases, runContext, frameworkHandle);
    }

    public void Cancel()
    {
        lock (cancelLock)
        {
            runCts?.Cancel();
        }
    }

    private static IEnumerable<TestCase> FilterTestCases(
        IEnumerable<TestCase> tests,
        IRunContext? runContext,
        IMessageLogger logger)
    {
        if (runContext == null)
        {
            return tests;
        }

        ITestCaseFilterExpression? filter;
        try
        {
            filter = runContext.GetTestCaseFilter(
                SupportedProperties.Keys,
                name => SupportedProperties.TryGetValue(name, out var prop) ? prop : null);
        }
        catch (TestPlatformFormatException ex)
        {
            logger.SendMessage(TestMessageLevel.Error, $"Invalid test filter: {ex.Message}");
            return [];
        }

        if (filter == null)
        {
            return tests;
        }

        return tests.Where(tc => filter.MatchTestCase(tc, propertyName => propertyName.ToLowerInvariant() switch
        {
            "fullyqualifiedname" => tc.FullyQualifiedName,
            "displayname" => tc.DisplayName,
            _ => null
        }));
    }

    private static TestResult BuildAggregatedResult(TestCase testCase, IReadOnlyList<Fact> facts)
    {
        var overallState = AggregateState(facts);
        var hasAssertions = facts.Any(f => f.Any());

        var outcome = overallState switch
        {
            ZeStatus.Passed when hasAssertions => TestOutcome.Passed,
            ZeStatus.Skipped or ZeStatus.Deferred => TestOutcome.Skipped,
            _ => TestOutcome.Failed
        };

        var result = new TestResult(testCase)
        {
            Duration = facts.Count > 0 ? facts.Max(f => f.Duration) : TimeSpan.Zero,
            Outcome = outcome
        };

        foreach (var fact in facts)
        {
            foreach (var assertion in fact)
            {
                result.Messages.Add(new TestResultMessage(TestResultMessage.StandardOutCategory, assertion.Message));
            }
        }

        if (outcome == TestOutcome.Failed)
        {
            var failures = facts
                .SelectMany(f => f)
                .Where(a => a.Status is ZeStatus.Failed or ZeStatus.Error)
                .ToArray();

            var errorMessages = failures
                .Select(a => a is AssertError err ? Unwrap(err.Ex).Message : a.Message)
                .Where(m => !string.IsNullOrEmpty(m))
                .ToArray();

            result.ErrorMessage = errorMessages.Length > 0
                ? string.Join(Environment.NewLine, errorMessages)
                : "Test failed without assertion output.";

            var stackTraces = failures
                .OfType<AssertError>()
                .Select(err => Unwrap(err.Ex))
                .Select(ex => ex.StackTrace ?? ex.ToString())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToArray();

            if (stackTraces.Length > 0)
            {
                result.ErrorStackTrace = string.Join(Environment.NewLine, stackTraces);
            }
        }

        return result;
    }

    private static ZeStatus AggregateState(IReadOnlyList<Fact> facts)
    {
        var state = ZeStatus.Passed;
        foreach (var fact in facts)
        {
            var current = fact.State;
            if (current == ZeStatus.Error)
            {
                return ZeStatus.Error;
            }

            if (current == ZeStatus.Failed)
            {
                state = ZeStatus.Failed;
            }
            else if (current == ZeStatus.Deferred && state != ZeStatus.Failed)
            {
                state = ZeStatus.Deferred;
            }
            else if (current == ZeStatus.Skipped && state == ZeStatus.Passed)
            {
                state = ZeStatus.Skipped;
            }
        }

        return state;
    }

    private static Exception Unwrap(Exception ex)
        => ex is TargetInvocationException tie && tie.InnerException != null
            ? Unwrap(tie.InnerException)
            : ex;
}
