using System.Reactive.Linq;
using System.Reflection;
using ZeUnit.Assertions;
using ZeUnit.TestRunners;

namespace ZeUnit.Tests;

public class EnumerableTestRunnerTests
{
    private sealed class MultiFactFixture
    {
        internal IEnumerable<Fact> YieldThreeWithMiddleFailure()
        {
            yield return true;
            yield return (false, "middle failure");
            yield return true;
        }

        internal IEnumerable<Fact> YieldThenThrow()
        {
            yield return true;
            throw new InvalidOperationException("boom in iterator");
        }
    }

    private sealed class FixtureFactory : IZeClassFactory
    {
        public object Get() => new MultiFactFixture();
        public void Dispose() { }
    }

    public async Task<Fact> EmitsAllYieldedFactsIncludingIntermediateFailures()
    {
        var method = typeof(MultiFactFixture).GetMethod(
            nameof(MultiFactFixture.YieldThreeWithMiddleFailure),
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        var test = new ZeTest { Name = "MultiFact", Method = method };
        var runner = new EnumerableTestRunner();

        var results = await runner.Run(test, new FixtureFactory(), []).ToArray();

        return (results.Length == 3, $"Expected 3 facts, got {results.Length}");
    }

    public async Task<Fact> PreservesEachFactStatusInOrder()
    {
        var method = typeof(MultiFactFixture).GetMethod(
            nameof(MultiFactFixture.YieldThreeWithMiddleFailure),
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        var test = new ZeTest { Name = "MultiFactStatuses", Method = method };
        var runner = new EnumerableTestRunner();

        var results = await runner.Run(test, new FixtureFactory(), []).ToArray();
        var states = results.Select(r => r.Item2.State).ToArray();

        return (states.SequenceEqual([ZeStatus.Passed, ZeStatus.Failed, ZeStatus.Passed]),
            $"Unexpected state sequence: {string.Join(", ", states)}");
    }

    public async Task<Fact> CapturesIteratorExceptionsAfterEarlierYields()
    {
        var method = typeof(MultiFactFixture).GetMethod(
            nameof(MultiFactFixture.YieldThenThrow),
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        var test = new ZeTest { Name = "YieldThenThrow", Method = method };
        var runner = new EnumerableTestRunner();

        var results = await runner.Run(test, new FixtureFactory(), []).ToArray();

        return (results.Length == 2
            && results[0].Item2.State == ZeStatus.Passed
            && results[1].Item2.Any(a => a is AssertError),
            $"Expected 1 passed + 1 AssertError fact, got {results.Length}");
    }
}
