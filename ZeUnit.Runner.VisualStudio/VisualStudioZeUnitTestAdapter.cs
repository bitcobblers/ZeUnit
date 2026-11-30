namespace ZeUnit.TestAdapter;

using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Adapter;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Logging;
using System.ComponentModel;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;

[FileExtension(".dll")]
[FileExtension(".exe")]
[Category("managed")]
[DefaultExecutorUri(Constants.ExecutorUri)]
[ExtensionUri(Constants.ExecutorUri)]
//[ExtensionUri(Constants.ExecutorUri)]
public class VisualStudioZeUnitTestAdapter : ITestDiscoverer, ITestExecutor
{
    private readonly ZeTestRunnerDiscovery testRunnerDiscovery;

    public VisualStudioZeUnitTestAdapter()
    {
        testRunnerDiscovery = new DefaultTestRunnerDiscovery();
    }

    public void DiscoverTests(IEnumerable<string> sources, IDiscoveryContext discoveryContext, IMessageLogger logger,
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
                var msTest = testBuilder.Build(test);
                discoverySink.SendTestCase(msTest);
            }
        }
    }

    public void RunTests(IEnumerable<TestCase>? tests, IRunContext? runContext, IFrameworkHandle? frameworkHandle)
    {
        frameworkHandle!.SendMessage(TestMessageLevel.Informational, "Running Tests");
        var sources = tests!.GroupBy(n => n.Source);
        var runnerList = testRunnerDiscovery.Runners();

        foreach (var source in sources)
        {
            var discovery = new ZeDiscovery(testRunnerDiscovery.SupportedTypes())
                .FromAssembly(source.Key);

            var testLookup = new Dictionary<ZeTest, TestCase>();
            var matchedZeTests = new List<ZeTest>();

            foreach (var testCase in source)
            {
                var zeTest = discovery.FirstOrDefault(z => z.Name == testCase.FullyQualifiedName);
                if (zeTest == null)
                {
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

            ZeDependencyScheduler.Run(matchedZeTests, runnerList).Do(pair =>
            {
                var (zeTest, zeFact) = pair;
                var testCase = testLookup[zeTest];
                var result = new TestResult(testCase)
                {
                    Duration = zeFact.Duration,
                    Outcome = zeFact.State switch
                    {
                        ZeStatus.Passed when zeFact.Any() => TestOutcome.Passed,
                        ZeStatus.Skipped or ZeStatus.Deferred => TestOutcome.Skipped,
                        _ => TestOutcome.Failed
                    }
                };

                foreach (var zeResult in zeFact)
                {
                    result.Messages.Add(new TestResultMessage(TestResultMessage.StandardOutCategory, zeResult.Message));
                }

                frameworkHandle.RecordResult(result);
                frameworkHandle.RecordEnd(testCase, result.Outcome);
            }).LastOrDefaultAsync().ToTask().GetAwaiter().GetResult();
        }
    }

    public void RunTests(IEnumerable<string>? sources, IRunContext? runContext, IFrameworkHandle? frameworkHandle)
    {
        frameworkHandle!.SendMessage(TestMessageLevel.Informational, "Starting Tests");

        var testCases =
            (from source in sources
             let builder = new TestCaseBuilder(source)
             let discoverer = new ZeDiscovery(testRunnerDiscovery.SupportedTypes()).FromAssembly(source)
             from test in discoverer
             select builder.Build(test))
            .ToArray();

        RunTests(testCases, runContext!, frameworkHandle!);
    }

    public void Cancel()
    {

    }
}