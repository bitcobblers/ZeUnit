using ZeUnit;
using ZeUnit.Assertions;

namespace Benchmarks.ZeUnit.AsyncTests;

public class AsyncBatchOneTests
{
    public async Task<Fact> AsyncCompute1() { await Task.Yield(); return (1 + 1).Is(2); }
    public async Task<Fact> AsyncCompute2() { await Task.Yield(); return (2 + 2).Is(4); }
    public async Task<Fact> AsyncCompute3() { await Task.Yield(); return (3 + 3).Is(6); }
    public async Task<Fact> AsyncCompute4() { await Task.Yield(); return (4 + 4).Is(8); }
    public async Task<Fact> AsyncCompute5() { await Task.Yield(); return (5 + 5).Is(10); }
    public async Task<Fact> AsyncCompute6() { await Task.Yield(); return (6 + 6).Is(12); }
    public async Task<Fact> AsyncCompute7() { await Task.Yield(); return (7 + 7).Is(14); }
    public async Task<Fact> AsyncCompute8() { await Task.Yield(); return (8 + 8).Is(16); }
    public async Task<Fact> AsyncCompute9() { await Task.Yield(); return (9 + 9).Is(18); }
    public async Task<Fact> AsyncCompute10() { await Task.Yield(); return (10 + 10).Is(20); }
}

public class AsyncBatchTwoTests
{
    public async Task<Fact> AsyncString1() { await Task.Yield(); return "async-1".StartsWithText("async"); }
    public async Task<Fact> AsyncString2() { await Task.Yield(); return "async-2".EndsWithText("-2"); }
    public async Task<Fact> AsyncString3() { await Task.Yield(); return "async-3".ContainsText("sync"); }
    public async Task<Fact> AsyncString4() { await Task.Yield(); return "async-4".Is("async-4"); }
    public async Task<Fact> AsyncString5() { await Task.Yield(); return "async-5".IsNot("other"); }
    public async Task<Fact> AsyncString6() { await Task.Yield(); return "async-6".MatchesRegex(@"async-\d"); }
    public async Task<Fact> AsyncString7() { await Task.Yield(); return "async-7".IsNotNull().Is("async-7"); }
    public async Task<Fact> AsyncString8() { await Task.Yield(); return "async-8".IsType<string>(); }
    public async Task<Fact> AsyncString9() { await Task.Yield(); return string.Empty.IsEmptyOrNull(); }
    public async Task<Fact> AsyncString10() { await Task.Yield(); return "async-10".ContainsText("10"); }
}

public class AsyncBatchThreeTests
{
    public async Task<Fact> AsyncRange1() { await Task.Yield(); return 10.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange2() { await Task.Yield(); return 20.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange3() { await Task.Yield(); return 30.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange4() { await Task.Yield(); return 40.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange5() { await Task.Yield(); return 50.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange6() { await Task.Yield(); return 60.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange7() { await Task.Yield(); return 70.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange8() { await Task.Yield(); return 80.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange9() { await Task.Yield(); return 90.IsBetween(1, 100); }
    public async Task<Fact> AsyncRange10() { await Task.Yield(); return 100.IsBetween(1, 100); }
}

public class AsyncBatchFourTests
{
    public async Task<Fact> AsyncCollection1() { await Task.Yield(); return new[] { 1 }.HasCount(1); }
    public async Task<Fact> AsyncCollection2() { await Task.Yield(); return new[] { 1, 2 }.HasCount(2); }
    public async Task<Fact> AsyncCollection3() { await Task.Yield(); return new[] { 1, 2, 3 }.HasItem(2); }
    public async Task<Fact> AsyncCollection4() { await Task.Yield(); return new[] { 1, 2, 3, 4 }.IsNotEmpty(); }
    public async Task<Fact> AsyncCollection5() { await Task.Yield(); return Array.Empty<int>().IsEmpty(); }
    public async Task<Fact> AsyncCollection6() { await Task.Yield(); return new[] { 2, 4, 6 }.SequenceIs([2, 4, 6]); }
    public async Task<Fact> AsyncCollection7() { await Task.Yield(); return Enumerable.Range(1, 5).HasCount(5); }
    public async Task<Fact> AsyncCollection8() { await Task.Yield(); return Enumerable.Range(1, 5).HasItem(5); }
    public async Task<Fact> AsyncCollection9() { await Task.Yield(); return new[] { "a", "b" }.HasItem("a"); }
    public async Task<Fact> AsyncCollection10() { await Task.Yield(); return new[] { "x", "y" }.HasCount(2); }
}

public class AsyncBatchFiveTests
{
    public async Task<Fact> AsyncCalc1() { await Task.FromResult(1); return new Benchmarks.Shared.AddOperation().Apply(0d, [1d, 2d])!.Value.Is(3d); }
    public async Task<Fact> AsyncCalc2() { await Task.FromResult(2); return new Benchmarks.Shared.AddOperation().Apply(0d, [2d, 3d])!.Value.Is(5d); }
    public async Task<Fact> AsyncCalc3() { await Task.FromResult(3); return new Benchmarks.Shared.AddOperation().Apply(0d, [3d, 4d])!.Value.Is(7d); }
    public async Task<Fact> AsyncCalc4() { await Task.FromResult(4); return new Benchmarks.Shared.AddOperation().Apply(0d, [4d, 5d])!.Value.Is(9d); }
    public async Task<Fact> AsyncCalc5() { await Task.FromResult(5); return new Benchmarks.Shared.AddOperation().Apply(0d, [5d, 6d])!.Value.Is(11d); }
    public async Task<Fact> AsyncException1() => await Is<InvalidOperationException>.ThrownAsync(async () => { await Task.Yield(); throw new InvalidOperationException("err"); });
    public async Task<Fact> AsyncException2() => await Is<ArgumentException>.ThrownAsync(async () => { await Task.Yield(); throw new ArgumentException("arg"); });
    public async Task<Fact> AsyncBool1() { await Task.Yield(); return true.True(); }
    public async Task<Fact> AsyncBool2() { await Task.Yield(); return false.False(); }
    public async Task<Fact> AsyncTaskCompleted() { await Task.CompletedTask; return 99.Is(99); }
}
