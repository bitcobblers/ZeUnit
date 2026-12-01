using System.Diagnostics;
using System.Reactive.Linq;
using System.Reflection;
using System.Text.Json;
using Benchmarks.ZeUnit.SimpleTests;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using Xunit.Runner.Common;
using Xunit.Sdk;
using Xunit.v3;
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Composers;
using NUnitAssert = NUnit.Framework.Assert;
using NUnitIs = NUnit.Framework.Is;
using NUnitDoes = NUnit.Framework.Does;
using XunitAssert = Xunit.Assert;

namespace Benchmarks.Runner;

internal static class Program
{
    private const int EngineWarmups = 3;
    private const int EngineIterations = 10;
    private const int MicroWarmups = 5_000;
    private const int MicroOpsPerIter = 50_000;
    private const int MicroIterations = 10;

    private static readonly string[] Categories =
    [
        "SimpleTests",
        "ParameterizedTests",
        "AsyncTests",
        "ConcurrencyTests",
        "DiCompositionTests",
        "MockingTests",
        "FileBindingTests",
        "LifecycleAndOrderingTests",
    ];

    private static readonly ITestFrameworkDiscoveryOptions XunitDiscoveryOptions =
        TestFrameworkOptions.ForDiscovery(new TestAssemblyConfiguration
        {
            IncludeSourceInformation = false,
            PreEnumerateTheories = true,
        });

    private static readonly ITestFrameworkExecutionOptions XunitCollectionsExecutionOptions =
        TestFrameworkOptions.ForExecution(new TestAssemblyConfiguration
        {
            ParallelMode = ParallelMode.Collections,
        });

    private static readonly ITestFrameworkExecutionOptions XunitParallelAllExecutionOptions =
        TestFrameworkOptions.ForExecution(new TestAssemblyConfiguration
        {
            ParallelMode = ParallelMode.All,
        });

    private sealed record TimingStats(
        double MinMs,
        double MedianMs,
        double MeanMs,
        double MaxMs,
        double StdDevMs,
        double MedianAllocKb,
        double[] SamplesMs);

    private sealed record MicroStats(
        double MedianNsPerOp,
        double MeanNsPerOp,
        double MinNsPerOp,
        double BytesPerOp);

    public static async Task<int> Main()
    {
        Environment.CurrentDirectory = AppContext.BaseDirectory;

        var zeAssembly = typeof(EqualitySimpleTests).Assembly;
        var xunitAssembly = typeof(global::Benchmarks.XUnit.SimpleTests.EqualitySimpleTests).Assembly;
        var nunitAssembly = typeof(global::Benchmarks.NUnit.SimpleTests.EqualitySimpleTests).Assembly;

        var zeVersion = typeof(ZeBuilder).Assembly.GetName().Version?.ToString() ?? "unknown";
        var xunitVersion = typeof(XunitTestFramework).Assembly.GetName().Version?.ToString() ?? "unknown";
        var nunitVersion = typeof(NUnitAssert).Assembly.GetName().Version?.ToString() ?? "unknown";

        Console.WriteLine("=== ZeUnit vs xUnit v3 vs NUnit 5 In-Process Benchmark Suite (.NET 10 Release) ===");
        Console.WriteLine($"Versions -> ZeUnit: {zeVersion} | xUnit (v3 core): {xunitVersion} | NUnit: {nunitVersion}");
        Console.WriteLine($"BaseDirectory: {AppContext.BaseDirectory}");

        // 1. Measure Cold (very first call) Discovery before any warmup
        var zeColdSw = Stopwatch.StartNew();
        long zeColdAlloc0 = GC.GetTotalAllocatedBytes(precise: true);
        var zeDiscovered = DiscoverZeUnit(zeAssembly);
        long zeColdAlloc1 = GC.GetTotalAllocatedBytes(precise: true);
        zeColdSw.Stop();

        var xColdSw = Stopwatch.StartNew();
        long xColdAlloc0 = GC.GetTotalAllocatedBytes(precise: true);
        var xController = CreateXunitController(xunitAssembly);
        var xDiscovered = await DiscoverXunitAsync(xController);
        long xColdAlloc1 = GC.GetTotalAllocatedBytes(precise: true);
        xColdSw.Stop();
        // Ensure TestContext initialization state flows for subsequent async execution benchmarks
        Xunit.TestContext.SetForInitialization(NullSink.Instance, diagnosticMessages: false, internalDiagnosticMessages: false);

        var nColdSw = Stopwatch.StartNew();
        long nColdAlloc0 = GC.GetTotalAllocatedBytes(precise: true);
        var nRunner = LoadNunitRunner(nunitAssembly);
        var nCount = nRunner.CountTestCases(TestFilter.Empty);
        long nColdAlloc1 = GC.GetTotalAllocatedBytes(precise: true);
        nColdSw.Stop();

        Console.WriteLine($"\nCold Discovery -> ZeUnit: {zeDiscovered.Count} tests ({zeColdSw.Elapsed.TotalMilliseconds:F2} ms, {(zeColdAlloc1 - zeColdAlloc0) / 1024.0:F1} KB)");
        Console.WriteLine($"Cold Discovery -> xUnit : {xDiscovered.Count} tests ({xColdSw.Elapsed.TotalMilliseconds:F2} ms, {(xColdAlloc1 - xColdAlloc0) / 1024.0:F1} KB)");
        Console.WriteLine($"Cold Discovery -> NUnit : {nCount} tests ({nColdSw.Elapsed.TotalMilliseconds:F2} ms, {(nColdAlloc1 - nColdAlloc0) / 1024.0:F1} KB)");

        if (zeDiscovered.Count != 444 || xDiscovered.Count != 444 || nCount != 444)
        {
            Console.Error.WriteLine($"ERROR: Discovery count mismatch! ZeUnit={zeDiscovered.Count}, xUnit={xDiscovered.Count}, NUnit={nCount}");
            return 1;
        }

        // Verify parity for full suite + every category before benchmarking
        await VerifyAllExecutionCounts(zeAssembly, zeDiscovered, xController, xDiscovered, nunitAssembly);

        // 2. Micro-benchmarks: Assertion overhead
        Console.WriteLine("\n=== A. Assertion Micro-Benchmarks (50,000 ops x 10 iters) ===");
        var assertions = RunAssertionMicroBenchmarks();

        // 3. Warm Discovery Benchmarks
        Console.WriteLine("\n=== B. Warm Discovery Benchmarks (3 warmups + 10 iters) ===");
        var discovery = new Dictionary<string, object>
        {
            ["Cold"] = new Dictionary<string, object>
            {
                ["ZeUnit"] = new { ms = Math.Round(zeColdSw.Elapsed.TotalMilliseconds, 3), alloc_kb = Math.Round((zeColdAlloc1 - zeColdAlloc0) / 1024.0, 2) },
                ["xUnit"] = new { ms = Math.Round(xColdSw.Elapsed.TotalMilliseconds, 3), alloc_kb = Math.Round((xColdAlloc1 - xColdAlloc0) / 1024.0, 2) },
                ["NUnit"] = new { ms = Math.Round(nColdSw.Elapsed.TotalMilliseconds, 3), alloc_kb = Math.Round((nColdAlloc1 - nColdAlloc0) / 1024.0, 2) },
            },
            ["Warm"] = new Dictionary<string, TimingStats>
            {
                ["ZeUnit"] = MeasureSync(EngineWarmups, EngineIterations, () => _ = DiscoverZeUnit(zeAssembly).Count),
                ["xUnit"] = await MeasureAsync(
                    EngineWarmups,
                    EngineIterations,
                    () => CreateXunitController(xunitAssembly),
                    async c => _ = (await DiscoverXunitAsync(c)).Count),
                ["NUnit"] = MeasureSync(EngineWarmups, EngineIterations, () =>
                {
                    var r = LoadNunitRunner(nunitAssembly);
                    _ = r.CountTestCases(TestFilter.Empty);
                }),
            }
        };
        PrintTimingRow("Warm Discovery", (Dictionary<string, TimingStats>)discovery["Warm"]);

        // 4. Execution Benchmarks (Full Suite + Each Category)
        Console.WriteLine("\n=== C. In-Process Execution Benchmarks (3 warmups + 10 iters) ===");
        var zeRunners = new ZeBuilder().Runners().ToArray();
        var execution = new Dictionary<string, Dictionary<string, TimingStats>>();

        // Full Suite
        var fullRow = new Dictionary<string, TimingStats>
        {
            ["ZeUnit"] = await MeasureAsync(
                EngineWarmups,
                EngineIterations,
                () => { ZeSingletonContainer.Reset(); return DiscoverZeUnit(zeAssembly); },
                tests => ExecuteZeUnitAsync(tests, zeRunners)),
            ["xUnit"] = await MeasureAsync(
                EngineWarmups,
                EngineIterations,
                static () => 0,
                _ => ExecuteXunitAsync(xController, xDiscovered, XunitCollectionsExecutionOptions)),
            ["xUnit_ParallelAll"] = await MeasureAsync(
                EngineWarmups,
                EngineIterations,
                static () => 0,
                _ => ExecuteXunitAsync(xController, xDiscovered, XunitParallelAllExecutionOptions)),
            ["NUnit"] = MeasureSync(EngineWarmups, EngineIterations, () => LoadNunitRunner(nunitAssembly), r => ExecuteNunit(r, TestFilter.Empty)),
        };
        execution["FullSuite"] = fullRow;
        PrintTimingRow("FullSuite (444)", fullRow);

        foreach (var category in Categories)
        {
            var xCatTests = FilterXunitCategory(xDiscovered, category);
            var nFilter = TestFilter.FromXml($"<filter><namespace>Benchmarks.NUnit.{category}</namespace></filter>");

            var row = new Dictionary<string, TimingStats>
            {
                ["ZeUnit"] = await MeasureAsync(
                    EngineWarmups,
                    EngineIterations,
                    () =>
                    {
                        ZeSingletonContainer.Reset();
                        return DiscoverZeUnit(zeAssembly)
                            .Where(t => t.Class?.Namespace?.EndsWith($".{category}", StringComparison.Ordinal) == true)
                            .ToList();
                    },
                    tests => ExecuteZeUnitAsync(tests, zeRunners)),
                ["xUnit"] = await MeasureAsync(
                    EngineWarmups,
                    EngineIterations,
                    static () => 0,
                    _ => ExecuteXunitAsync(xController, xCatTests, XunitCollectionsExecutionOptions)),
                ["xUnit_ParallelAll"] = await MeasureAsync(
                    EngineWarmups,
                    EngineIterations,
                    static () => 0,
                    _ => ExecuteXunitAsync(xController, xCatTests, XunitParallelAllExecutionOptions)),
                ["NUnit"] = MeasureSync(EngineWarmups, EngineIterations, () => LoadNunitRunner(nunitAssembly), r => ExecuteNunit(r, nFilter)),
            };
            execution[category] = row;
            PrintTimingRow($"{category} ({xCatTests.Count})", row);
        }

        var output = new
        {
            runtime = Environment.Version.ToString(),
            versions = new
            {
                ZeUnit = zeVersion,
                xUnit = xunitVersion,
                NUnit = nunitVersion,
            },
            testCount = 444,
            passedCount = 442,
            skippedCount = 2,
            assertions,
            discovery,
            execution,
        };

        const string outPath = "/tmp/zeunit-bench-inproc.json";
        File.WriteAllText(outPath, JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"\nSaved in-process benchmark JSON to {outPath}");
        return 0;
    }

    private static List<ZeTest> DiscoverZeUnit(Assembly asm) =>
        new ZeBuilder().With(d => d.FromAssembly(asm)).GetDiscovery().ToList();

    private static InProcessFrontController CreateXunitController(Assembly xunitAssembly)
    {
        Xunit.TestContext.SetForInitialization(NullSink.Instance, diagnosticMessages: false, internalDiagnosticMessages: false);
        return new(ExtensibilityPointFactory.GetTestFramework(xunitAssembly), xunitAssembly, null);
    }

    private static async Task<List<ITestCase>> DiscoverXunitAsync(InProcessFrontController controller)
    {
        var cases = new List<ITestCase>();
        using var cts = new CancellationTokenSource();
        await controller.Find(
            messageSink: NullSink.Instance,
            options: XunitDiscoveryOptions,
            filter: static _ => true,
            cancellationTokenSource: cts,
            discoveryCallback: (testCase, include) =>
            {
                if (include)
                {
                    cases.Add(testCase);
                }
                return new ValueTask<bool>(true);
            });
        return cases;
    }

    private static List<ITestCase> FilterXunitCategory(List<ITestCase> allCases, string category)
    {
        var expectedNs = $"Benchmarks.XUnit.{category}";
        return allCases
            .Where(tc => string.Equals(tc.TestClassNamespace, expectedNs, StringComparison.Ordinal))
            .ToList();
    }

    private static NUnitTestAssemblyRunner LoadNunitRunner(Assembly asm)
    {
        var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
        runner.Load(asm, new Dictionary<string, object>());
        return runner;
    }

    private static async Task<(int Passed, int Skipped, int Failed)> ExecuteZeUnitAsync(
        IReadOnlyCollection<ZeTest> tests, ZeTestRunner[] runners)
    {
        var results = await ZeDependencyScheduler.Run(tests, runners).ToList();
        var perTest = new Dictionary<ZeTest, ZeStatus>();
        foreach (var (test, fact) in results)
        {
            if (!perTest.TryGetValue(test, out var current))
            {
                perTest[test] = fact.State;
            }
            else if (fact.State is ZeStatus.Error or ZeStatus.Failed ||
                     (current == ZeStatus.Passed && fact.State is ZeStatus.Skipped or ZeStatus.Deferred))
            {
                perTest[test] = fact.State;
            }
        }

        int passed = 0, skipped = 0, failed = 0;
        foreach (var state in perTest.Values)
        {
            if (state == ZeStatus.Passed) passed++;
            else if (state is ZeStatus.Skipped or ZeStatus.Deferred) skipped++;
            else failed++;
        }
        return (passed, skipped, failed);
    }

    private static async Task<(int Passed, int Skipped, int Failed)> ExecuteXunitAsync(
        InProcessFrontController controller,
        IReadOnlyCollection<ITestCase> cases,
        ITestFrameworkExecutionOptions options)
    {
        var sink = new ExecutionSink();
        using var cts = new CancellationTokenSource();
        await controller.Run(sink, options, cases, cts);
        sink.Done.Wait();
        return (sink.Passed, sink.Skipped, sink.Failed);
    }

    private static (int Passed, int Skipped, int Failed) ExecuteNunit(
        NUnitTestAssemblyRunner runner, TestFilter filter)
    {
        var result = runner.Run(TestListener.NULL, filter);
        return (result.PassCount, result.SkipCount, result.FailCount);
    }

    private static async Task VerifyAllExecutionCounts(
        Assembly zeAsm,
        List<ZeTest> zeAll,
        InProcessFrontController xController,
        List<ITestCase> xAll,
        Assembly nAsm)
    {
        var zeRunners = new ZeBuilder().Runners().ToArray();
        var zFull = await ExecuteZeUnitAsync(zeAll, zeRunners);
        var xFull = await ExecuteXunitAsync(xController, xAll, XunitCollectionsExecutionOptions);
        var xFullAll = await ExecuteXunitAsync(xController, xAll, XunitParallelAllExecutionOptions);
        var nFull = ExecuteNunit(LoadNunitRunner(nAsm), TestFilter.Empty);

        Console.WriteLine($"\nParity Full -> ZeUnit=({zFull.Passed}p/{zFull.Skipped}s/{zFull.Failed}f) " +
                          $"xUnit(Col)=({xFull.Passed}p/{xFull.Skipped}s/{xFull.Failed}f) " +
                          $"xUnit(All)=({xFullAll.Passed}p/{xFullAll.Skipped}s/{xFullAll.Failed}f) " +
                          $"NUnit=({nFull.Passed}p/{nFull.Skipped}s/{nFull.Failed}f)");

        if (zFull != (442, 2, 0) || xFull != (442, 2, 0) || xFullAll != (442, 2, 0) || nFull != (442, 2, 0))
        {
            throw new InvalidOperationException("Full suite execution count mismatch across frameworks!");
        }

        foreach (var cat in Categories)
        {
            ZeSingletonContainer.Reset();
            var zCat = DiscoverZeUnit(zeAsm)
                .Where(t => t.Class?.Namespace?.EndsWith($".{cat}", StringComparison.Ordinal) == true)
                .ToList();
            var xCat = FilterXunitCategory(xAll, cat);
            var nFilter = TestFilter.FromXml($"<filter><namespace>Benchmarks.NUnit.{cat}</namespace></filter>");

            var zr = await ExecuteZeUnitAsync(zCat, zeRunners);
            var xr = await ExecuteXunitAsync(xController, xCat, XunitCollectionsExecutionOptions);
            var xra = await ExecuteXunitAsync(xController, xCat, XunitParallelAllExecutionOptions);
            var nr = ExecuteNunit(LoadNunitRunner(nAsm), nFilter);

            if (zr.Failed != 0 || xr.Failed != 0 || xra.Failed != 0 || nr.Failed != 0 || zr != xr || xr != xra || xr != nr)
            {
                throw new InvalidOperationException($"Category {cat} mismatch: Z={zr}, X(Col)={xr}, X(All)={xra}, N={nr}");
            }
        }
        Console.WriteLine("All 8 categories verified with 100% identical Pass/Skip/Fail counts across ZeUnit, xUnit (Collections & ParallelAll), and NUnit.");
    }

    private static Dictionary<string, Dictionary<string, MicroStats>> RunAssertionMicroBenchmarks()
    {
        var result = new Dictionary<string, Dictionary<string, MicroStats>>();
        var arr = new[] { 1, 2, 3, 4, 5 };
        var expectedArr = new[] { 1, 2, 3, 4, 5 };
        object textObj = "ZeUnit-Benchmark";
        const string sample = "ZeUnit-Framework-2026";
        Action throwing = static () => throw new InvalidOperationException("boom");

        result["ScalarEquality"] = MeasureMicroSet(
            () => 42.Is(42).State == ZeStatus.Passed ? 1 : 0,
            () => { XunitAssert.Equal(42, 42); return 1; },
            () => { NUnitAssert.That(42, NUnitIs.EqualTo(42)); return 1; });

        result["ChainedMulti"] = MeasureMicroSet(
            () => textObj.IsNotNull().IsType<string>().Is("ZeUnit-Benchmark").State == ZeStatus.Passed ? 1 : 0,
            () => { XunitAssert.NotNull(textObj); var s = XunitAssert.IsType<string>(textObj); XunitAssert.Equal("ZeUnit-Benchmark", s); return 1; },
            () => { NUnitAssert.That(textObj, NUnitIs.Not.Null.And.TypeOf<string>().And.EqualTo("ZeUnit-Benchmark")); return 1; });

        result["StringMatch"] = MeasureMicroSet(
            () => sample.StartsWithText("ZeUnit").ContainsText("Framework").MatchesRegex(@"^ZeUnit-\w+-\d{4}$").State == ZeStatus.Passed ? 1 : 0,
            () => { XunitAssert.StartsWith("ZeUnit", sample); XunitAssert.Contains("Framework", sample); XunitAssert.Matches(@"^ZeUnit-\w+-\d{4}$", sample); return 1; },
            () => { NUnitAssert.That(sample, NUnitDoes.StartWith("ZeUnit").And.Contain("Framework").And.Match(@"^ZeUnit-\w+-\d{4}$")); return 1; });

        result["CollectionCheck"] = MeasureMicroSet(
            () => arr.IsNotEmpty().HasCount(5).HasItem(3).SequenceIs(expectedArr).State == ZeStatus.Passed ? 1 : 0,
            () => { XunitAssert.NotEmpty(arr); XunitAssert.Equal(5, arr.Length); XunitAssert.Contains(3, arr); XunitAssert.Equal(expectedArr, arr); return 1; },
            () => { NUnitAssert.That(arr, NUnitIs.Not.Empty.And.Length.EqualTo(5).And.Contain(3).And.EqualTo(expectedArr)); return 1; });

        result["ExceptionThrown"] = MeasureMicroSet(
            () => global::ZeUnit.Assertions.Is<InvalidOperationException>.Thrown(throwing).State == ZeStatus.Passed ? 1 : 0,
            () => { XunitAssert.Throws<InvalidOperationException>(throwing); return 1; },
            () => { NUnitAssert.Throws<InvalidOperationException>(() => throwing()); return 1; },
            innerOps: 10_000);

        foreach (var (name, row) in result)
        {
            Console.WriteLine(
                $"  {name,-18} | ZeUnit: {row["ZeUnit"].MedianNsPerOp,8:F1} ns ({row["ZeUnit"].BytesPerOp,6:F0} B) | " +
                $"xUnit: {row["xUnit"].MedianNsPerOp,8:F1} ns ({row["xUnit"].BytesPerOp,6:F0} B) | " +
                $"NUnit: {row["NUnit"].MedianNsPerOp,8:F1} ns ({row["NUnit"].BytesPerOp,6:F0} B)");
        }

        return result;
    }

    private static Dictionary<string, MicroStats> MeasureMicroSet(
        Func<int> zeOp, Func<int> xOp, Func<int> nOp, int innerOps = MicroOpsPerIter) =>
        new()
        {
            ["ZeUnit"] = MeasureMicro(zeOp, innerOps),
            ["xUnit"] = MeasureMicro(xOp, innerOps),
            ["NUnit"] = MeasureMicro(nOp, innerOps),
        };

    private static MicroStats MeasureMicro(Func<int> op, int innerOps)
    {
        int sink = 0;
        for (int i = 0; i < MicroWarmups; i++) sink ^= op();

        var nsSamples = new double[MicroIterations];
        var bytesSamples = new double[MicroIterations];

        for (int iter = 0; iter < MicroIterations; iter++)
        {
            ForceGc();
            long allocBefore = GC.GetTotalAllocatedBytes(precise: true);
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < innerOps; i++) sink ^= op();
            sw.Stop();
            long allocAfter = GC.GetTotalAllocatedBytes(precise: true);

            nsSamples[iter] = sw.Elapsed.TotalNanoseconds / innerOps;
            bytesSamples[iter] = (double)(allocAfter - allocBefore) / innerOps;
        }

        if (sink == int.MinValue) Console.Write(sink);
        Array.Sort(nsSamples);
        Array.Sort(bytesSamples);

        return new MicroStats(
            Math.Round(Median(nsSamples), 2),
            Math.Round(nsSamples.Average(), 2),
            Math.Round(nsSamples[0], 2),
            Math.Round(Median(bytesSamples), 1));
    }

    private static TimingStats MeasureSync(int warmups, int iterations, Action action) =>
        MeasureSync<object?>(warmups, iterations, static () => null, _ => action());

    private static TimingStats MeasureSync<TState>(int warmups, int iterations, Func<TState> setup, Action<TState> action)
    {
        for (int i = 0; i < warmups; i++)
        {
            var warmupState = setup();
            action(warmupState);
        }

        var samples = new double[iterations];
        var allocs = new double[iterations];
        for (int i = 0; i < iterations; i++)
        {
            var state = setup();
            ForceGc();
            long alloc0 = GC.GetTotalAllocatedBytes(precise: true);
            var sw = Stopwatch.StartNew();
            action(state);
            sw.Stop();
            long alloc1 = GC.GetTotalAllocatedBytes(precise: true);
            samples[i] = Math.Round(sw.Elapsed.TotalMilliseconds, 3);
            allocs[i] = (alloc1 - alloc0) / 1024.0;
        }
        return BuildTimingStats(samples, allocs);
    }

    private static async Task<TimingStats> MeasureAsync<TState>(int warmups, int iterations, Func<TState> setup, Func<TState, Task> action)
    {
        for (int i = 0; i < warmups; i++)
        {
            var warmupState = setup();
            await action(warmupState);
        }

        var samples = new double[iterations];
        var allocs = new double[iterations];
        for (int i = 0; i < iterations; i++)
        {
            var state = setup();
            ForceGc();
            long alloc0 = GC.GetTotalAllocatedBytes(precise: true);
            var sw = Stopwatch.StartNew();
            await action(state);
            sw.Stop();
            long alloc1 = GC.GetTotalAllocatedBytes(precise: true);
            samples[i] = Math.Round(sw.Elapsed.TotalMilliseconds, 3);
            allocs[i] = (alloc1 - alloc0) / 1024.0;
        }
        return BuildTimingStats(samples, allocs);
    }

    private static TimingStats BuildTimingStats(double[] samples, double[] allocs)
    {
        var sorted = (double[])samples.Clone();
        Array.Sort(sorted);
        Array.Sort(allocs);
        double mean = sorted.Average();
        double variance = sorted.Sum(x => (x - mean) * (x - mean)) / Math.Max(1, sorted.Length - 1);
        return new TimingStats(
            Math.Round(sorted[0], 3),
            Math.Round(Median(sorted), 3),
            Math.Round(mean, 3),
            Math.Round(sorted[^1], 3),
            Math.Round(Math.Sqrt(variance), 3),
            Math.Round(Median(allocs), 2),
            samples);
    }

    private static double Median(double[] sorted)
    {
        int mid = sorted.Length / 2;
        return sorted.Length % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) / 2.0 : sorted[mid];
    }

    private static void ForceGc()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static void PrintTimingRow(string label, Dictionary<string, TimingStats> row)
    {
        var parallelAll = row.TryGetValue("xUnit_ParallelAll", out var pAll)
            ? $" | xUnit(All): {pAll.MedianMs,7:F2} ms ({pAll.MedianAllocKb,7:F1} KB)"
            : string.Empty;
        Console.WriteLine(
            $"  {label,-28} | ZeUnit: {row["ZeUnit"].MedianMs,7:F2} ms ({row["ZeUnit"].MedianAllocKb,7:F1} KB) | " +
            $"xUnit: {row["xUnit"].MedianMs,7:F2} ms ({row["xUnit"].MedianAllocKb,7:F1} KB){parallelAll} | " +
            $"NUnit: {row["NUnit"].MedianMs,7:F2} ms ({row["NUnit"].MedianAllocKb,7:F1} KB)");
    }

    private sealed class NullSink : IMessageSink
    {
        public static readonly NullSink Instance = new();
        public bool OnMessage(IMessageSinkMessage message) => true;
    }

    private sealed class ExecutionSink : IMessageSink
    {
        private int _passed;
        private int _skipped;
        private int _failed;
        public int Passed => _passed;
        public int Skipped => _skipped;
        public int Failed => _failed;
        public ManualResetEventSlim Done { get; } = new(false);

        public bool OnMessage(IMessageSinkMessage message)
        {
            switch (message)
            {
                case ITestPassed:
                    Interlocked.Increment(ref _passed);
                    break;
                case ITestSkipped:
                    Interlocked.Increment(ref _skipped);
                    break;
                case ITestFailed:
                    Interlocked.Increment(ref _failed);
                    break;
                case ITestAssemblyFinished:
                    Done.Set();
                    break;
            }
            return true;
        }
    }
}
