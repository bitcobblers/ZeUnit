using System.Reactive.Linq;
using System.Reflection;
using ZeUnit.Assertions;
using ZeUnit.Binders;

namespace ZeUnit.Tests;

public class DeferredAndZeroAllocTests
{
    public Fact DeferredLoadFileReadsContentWrittenAfterDependsOnStep()
    {
        var typeInfo = typeof(ProducerConsumerTarget).GetTypeInfo();
        var factory = new SingletonLifecycleFactory(typeInfo, new ComposerClassFactory(typeInfo));
        var instance = (ProducerConsumerTarget)factory.Get();
        var tempFile = instance.PathValue;

        try
        {
            var writeMethod = typeof(ProducerConsumerTarget).GetMethod(
                nameof(ProducerConsumerTarget.WritePayload),
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            var readMethod = typeof(ProducerConsumerTarget).GetMethod(
                nameof(ProducerConsumerTarget.ReadPayload),
                BindingFlags.Instance | BindingFlags.NonPublic)!;

            // Bind [LoadFile] before tempFile exists on disk.
            using var composer = new LoadFileMethodComposer(new LoadFileAttribute(tempFile));
            var activation = composer.Get(readMethod).Single();

            var producerTest = new ZeTest
            {
                Name = "Deferred::WritePayload",
                Class = typeInfo,
                ClassFactory = factory,
                Method = writeMethod,
                Arguments = () => Array.Empty<object>(),
                DependsOn = Array.Empty<string>()
            };

            var consumerTest = new ZeTest
            {
                Name = "Deferred::ReadPayload",
                Class = typeInfo,
                ClassFactory = factory,
                Method = readMethod,
                Arguments = activation.ArgumentsFactory ?? (() => activation.Arguments),
                DependsOn = [$"{typeInfo.FullName}:{nameof(ProducerConsumerTarget.WritePayload)}"]
            };

            var results = ZeDependencyScheduler
                .Run([consumerTest, producerTest], new DefaultTestRunnerDiscovery().Runners())
                .ToList()
                .Wait();

            return (results.Count == 2 && results.All(r => r.Item2.State == ZeStatus.Passed))
                .True("Expected deferred [LoadFile] consumer to run after [DependsOn] writer and pass.");
        }
        finally
        {
            factory.Dispose();
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    public Fact CodeInfoIsResolvedLazilyOnAccess()
    {
        var discovery = new ZeDiscovery(new DefaultTestRunnerDiscovery().SupportedTypes())
            .FromAssembly(typeof(DeferredAndZeroAllocTests).Assembly);

        var target = discovery.First(t => t.Method?.Name == nameof(CodeInfoIsResolvedLazilyOnAccess));
        var info = target.CodeInfo;

        return (info != null && info.FileName.EndsWith("DeferredAndZeroAllocTests.cs", StringComparison.Ordinal) && info.LineNumber > 0)
            .True("Expected lazy CodeInfo to resolve file path and positive line number.");
    }

    public Fact SharedPassedSingletonDoesNotLeakDurationInRunner()
    {
        var typeInfo = typeof(ProducerConsumerTarget).GetTypeInfo();
        using var factory = new TransientLifecycleFactory(typeInfo, new ComposerClassFactory(typeInfo));
        var method = typeof(ProducerConsumerTarget).GetMethod(
            nameof(ProducerConsumerTarget.ReturnSharedPassed),
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        var test = new ZeTest
        {
            Name = "SharedPassed::DurationCheck",
            Class = typeInfo,
            ClassFactory = factory,
            Method = method,
            Arguments = () => Array.Empty<object>(),
            DependsOn = Array.Empty<string>()
        };

        var runner = new ZeRunner(new DefaultTestRunnerDiscovery().Runners());
        var (_, emitted) = runner.Run(test, factory).FirstAsync().Wait();

        return (Fact.Passed.Duration == TimeSpan.Zero
            && emitted.Duration > TimeSpan.Zero
            && emitted.State == ZeStatus.Passed
            && emitted.First() is AssertPassed)
            .True("Shared Fact.Passed must stay immutable across ZeRunner executions.");
    }

    public Fact AssertionChainEnumerationAndMixedFailureWorkOnFastPath()
    {
        var passing = "alpha"
            .StartsWithText("al")
            .ContainsText("ph")
            .IsNotNull()
            .Is("alpha")
            .IsType<string>();

        var passingCount = passing.Count();

        var mixed = "alpha"
            .IsNotNull()
            .Is("beta");

        return (passing.State == ZeStatus.Passed
            && passingCount == 5
            && passing.All(a => a is AssertPassed)
            && mixed.State == ZeStatus.Failed
            && mixed.Count() == 2
            && mixed.First() is AssertPassed
            && mixed.Last() is AssertFailed)
            .True("Fast-path assertions should preserve enumeration counts and failure diagnostics.");
    }

    private sealed class ProducerConsumerTarget : ReEntrySuite
    {
        private readonly string filePath;

        public ProducerConsumerTarget()
        {
            filePath = Path.Combine(Path.GetTempPath(), $"zeunit-deferred-{Guid.NewGuid():N}.txt");
        }

        internal Fact WritePayload()
        {
            File.WriteAllText(filePath, "written-after-discovery");
            return File.Exists(filePath).True();
        }

        internal Fact ReadPayload(string content) => content.Is("written-after-discovery");

        internal Fact ReturnSharedPassed()
        {
            Thread.Sleep(5);
            return Fact.Passed;
        }

        internal string PathValue => filePath;
    }
}
