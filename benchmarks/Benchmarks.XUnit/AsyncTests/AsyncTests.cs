using Xunit;

namespace Benchmarks.XUnit.AsyncTests;

public class AsyncBatchOneTests
{
    [Fact] public async Task AsyncCompute1() { await Task.Yield(); Assert.Equal(2, 1 + 1); }
    [Fact] public async Task AsyncCompute2() { await Task.Yield(); Assert.Equal(4, 2 + 2); }
    [Fact] public async Task AsyncCompute3() { await Task.Yield(); Assert.Equal(6, 3 + 3); }
    [Fact] public async Task AsyncCompute4() { await Task.Yield(); Assert.Equal(8, 4 + 4); }
    [Fact] public async Task AsyncCompute5() { await Task.Yield(); Assert.Equal(10, 5 + 5); }
    [Fact] public async Task AsyncCompute6() { await Task.Yield(); Assert.Equal(12, 6 + 6); }
    [Fact] public async Task AsyncCompute7() { await Task.Yield(); Assert.Equal(14, 7 + 7); }
    [Fact] public async Task AsyncCompute8() { await Task.Yield(); Assert.Equal(16, 8 + 8); }
    [Fact] public async Task AsyncCompute9() { await Task.Yield(); Assert.Equal(18, 9 + 9); }
    [Fact] public async Task AsyncCompute10() { await Task.Yield(); Assert.Equal(20, 10 + 10); }
}

public class AsyncBatchTwoTests
{
    [Fact] public async Task AsyncString1() { await Task.Yield(); Assert.StartsWith("async", "async-1"); }
    [Fact] public async Task AsyncString2() { await Task.Yield(); Assert.EndsWith("-2", "async-2"); }
    [Fact] public async Task AsyncString3() { await Task.Yield(); Assert.Contains("sync", "async-3"); }
    [Fact] public async Task AsyncString4() { await Task.Yield(); Assert.Equal("async-4", "async-4"); }
    [Fact] public async Task AsyncString5() { await Task.Yield(); Assert.NotEqual("other", "async-5"); }
    [Fact] public async Task AsyncString6() { await Task.Yield(); Assert.Matches(@"async-\d", "async-6"); }
    [Fact] public async Task AsyncString7() { await Task.Yield(); var s = "async-7"; Assert.NotNull(s); Assert.Equal("async-7", s); }
    [Fact] public async Task AsyncString8() { await Task.Yield(); Assert.IsType<string>("async-8"); }
    [Fact] public async Task AsyncString9() { await Task.Yield(); Assert.True(string.IsNullOrEmpty(string.Empty)); }
    [Fact] public async Task AsyncString10() { await Task.Yield(); Assert.Contains("10", "async-10"); }
}

public class AsyncBatchThreeTests
{
    [Fact] public async Task AsyncRange1() { await Task.Yield(); Assert.InRange(10, 1, 100); }
    [Fact] public async Task AsyncRange2() { await Task.Yield(); Assert.InRange(20, 1, 100); }
    [Fact] public async Task AsyncRange3() { await Task.Yield(); Assert.InRange(30, 1, 100); }
    [Fact] public async Task AsyncRange4() { await Task.Yield(); Assert.InRange(40, 1, 100); }
    [Fact] public async Task AsyncRange5() { await Task.Yield(); Assert.InRange(50, 1, 100); }
    [Fact] public async Task AsyncRange6() { await Task.Yield(); Assert.InRange(60, 1, 100); }
    [Fact] public async Task AsyncRange7() { await Task.Yield(); Assert.InRange(70, 1, 100); }
    [Fact] public async Task AsyncRange8() { await Task.Yield(); Assert.InRange(80, 1, 100); }
    [Fact] public async Task AsyncRange9() { await Task.Yield(); Assert.InRange(90, 1, 100); }
    [Fact] public async Task AsyncRange10() { await Task.Yield(); Assert.InRange(100, 1, 100); }
}

public class AsyncBatchFourTests
{
    [Fact] public async Task AsyncCollection1() { await Task.Yield(); Assert.Single(new[] { 1 }); }
    [Fact] public async Task AsyncCollection2() { await Task.Yield(); Assert.Equal(2, new[] { 1, 2 }.Length); }
    [Fact] public async Task AsyncCollection3() { await Task.Yield(); Assert.Contains(2, new[] { 1, 2, 3 }); }
    [Fact] public async Task AsyncCollection4() { await Task.Yield(); Assert.NotEmpty(new[] { 1, 2, 3, 4 }); }
    [Fact] public async Task AsyncCollection5() { await Task.Yield(); Assert.Empty(Array.Empty<int>()); }
    [Fact] public async Task AsyncCollection6() { await Task.Yield(); Assert.Equal([2, 4, 6], new[] { 2, 4, 6 }); }
    [Fact] public async Task AsyncCollection7() { await Task.Yield(); Assert.Equal(5, Enumerable.Range(1, 5).Count()); }
    [Fact] public async Task AsyncCollection8() { await Task.Yield(); Assert.Contains(5, Enumerable.Range(1, 5)); }
    [Fact] public async Task AsyncCollection9() { await Task.Yield(); Assert.Contains("a", new[] { "a", "b" }); }
    [Fact] public async Task AsyncCollection10() { await Task.Yield(); Assert.Equal(2, new[] { "x", "y" }.Length); }
}

public class AsyncBatchFiveTests
{
    [Fact] public async Task AsyncCalc1() { await Task.FromResult(1); Assert.Equal(3d, new Benchmarks.Shared.AddOperation().Apply(0d, [1d, 2d])); }
    [Fact] public async Task AsyncCalc2() { await Task.FromResult(2); Assert.Equal(5d, new Benchmarks.Shared.AddOperation().Apply(0d, [2d, 3d])); }
    [Fact] public async Task AsyncCalc3() { await Task.FromResult(3); Assert.Equal(7d, new Benchmarks.Shared.AddOperation().Apply(0d, [3d, 4d])); }
    [Fact] public async Task AsyncCalc4() { await Task.FromResult(4); Assert.Equal(9d, new Benchmarks.Shared.AddOperation().Apply(0d, [4d, 5d])); }
    [Fact] public async Task AsyncCalc5() { await Task.FromResult(5); Assert.Equal(11d, new Benchmarks.Shared.AddOperation().Apply(0d, [5d, 6d])); }
    [Fact] public Task AsyncException1() => Assert.ThrowsAsync<InvalidOperationException>(async () => { await Task.Yield(); throw new InvalidOperationException("err"); });
    [Fact] public Task AsyncException2() => Assert.ThrowsAsync<ArgumentException>(async () => { await Task.Yield(); throw new ArgumentException("arg"); });
    [Fact] public async Task AsyncBool1() { await Task.Yield(); Assert.True(true); }
    [Fact] public async Task AsyncBool2() { await Task.Yield(); Assert.False(false); }
    [Fact] public async Task AsyncTaskCompleted() { await Task.CompletedTask; Assert.Equal(99, 99); }
}
