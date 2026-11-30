using NUnit.Framework;

namespace Benchmarks.NUnit.AsyncTests;

public class AsyncBatchOneTests
{
    [Test] public async Task AsyncCompute1() { await Task.Yield(); Assert.That(1 + 1, Is.EqualTo(2)); }
    [Test] public async Task AsyncCompute2() { await Task.Yield(); Assert.That(2 + 2, Is.EqualTo(4)); }
    [Test] public async Task AsyncCompute3() { await Task.Yield(); Assert.That(3 + 3, Is.EqualTo(6)); }
    [Test] public async Task AsyncCompute4() { await Task.Yield(); Assert.That(4 + 4, Is.EqualTo(8)); }
    [Test] public async Task AsyncCompute5() { await Task.Yield(); Assert.That(5 + 5, Is.EqualTo(10)); }
    [Test] public async Task AsyncCompute6() { await Task.Yield(); Assert.That(6 + 6, Is.EqualTo(12)); }
    [Test] public async Task AsyncCompute7() { await Task.Yield(); Assert.That(7 + 7, Is.EqualTo(14)); }
    [Test] public async Task AsyncCompute8() { await Task.Yield(); Assert.That(8 + 8, Is.EqualTo(16)); }
    [Test] public async Task AsyncCompute9() { await Task.Yield(); Assert.That(9 + 9, Is.EqualTo(18)); }
    [Test] public async Task AsyncCompute10() { await Task.Yield(); Assert.That(10 + 10, Is.EqualTo(20)); }
}

public class AsyncBatchTwoTests
{
    [Test] public async Task AsyncString1() { await Task.Yield(); Assert.That("async-1", Does.StartWith("async")); }
    [Test] public async Task AsyncString2() { await Task.Yield(); Assert.That("async-2", Does.EndWith("-2")); }
    [Test] public async Task AsyncString3() { await Task.Yield(); Assert.That("async-3", Does.Contain("sync")); }
    [Test] public async Task AsyncString4() { await Task.Yield(); Assert.That("async-4", Is.EqualTo("async-4")); }
    [Test] public async Task AsyncString5() { await Task.Yield(); Assert.That("async-5", Is.Not.EqualTo("other")); }
    [Test] public async Task AsyncString6() { await Task.Yield(); Assert.That("async-6", Does.Match(@"async-\d")); }
    [Test] public async Task AsyncString7() { await Task.Yield(); var s = "async-7"; Assert.That(s, Is.Not.Null.And.EqualTo("async-7")); }
    [Test] public async Task AsyncString8() { await Task.Yield(); Assert.That("async-8", Is.TypeOf<string>()); }
    [Test] public async Task AsyncString9() { await Task.Yield(); Assert.That(string.Empty, Is.Null.Or.Empty); }
    [Test] public async Task AsyncString10() { await Task.Yield(); Assert.That("async-10", Does.Contain("10")); }
}

public class AsyncBatchThreeTests
{
    [Test] public async Task AsyncRange1() { await Task.Yield(); Assert.That(10, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange2() { await Task.Yield(); Assert.That(20, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange3() { await Task.Yield(); Assert.That(30, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange4() { await Task.Yield(); Assert.That(40, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange5() { await Task.Yield(); Assert.That(50, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange6() { await Task.Yield(); Assert.That(60, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange7() { await Task.Yield(); Assert.That(70, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange8() { await Task.Yield(); Assert.That(80, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange9() { await Task.Yield(); Assert.That(90, Is.InRange(1, 100)); }
    [Test] public async Task AsyncRange10() { await Task.Yield(); Assert.That(100, Is.InRange(1, 100)); }
}

public class AsyncBatchFourTests
{
    [Test] public async Task AsyncCollection1() { await Task.Yield(); Assert.That(new[] { 1 }, Has.Length.EqualTo(1)); }
    [Test] public async Task AsyncCollection2() { await Task.Yield(); Assert.That(new[] { 1, 2 }, Has.Length.EqualTo(2)); }
    [Test] public async Task AsyncCollection3() { await Task.Yield(); Assert.That(new[] { 1, 2, 3 }, Does.Contain(2)); }
    [Test] public async Task AsyncCollection4() { await Task.Yield(); Assert.That(new[] { 1, 2, 3, 4 }, Is.Not.Empty); }
    [Test] public async Task AsyncCollection5() { await Task.Yield(); Assert.That(Array.Empty<int>(), Is.Empty); }
    [Test] public async Task AsyncCollection6() { await Task.Yield(); Assert.That(new[] { 2, 4, 6 }, Is.EqualTo(new[] { 2, 4, 6 })); }
    [Test] public async Task AsyncCollection7() { await Task.Yield(); Assert.That(Enumerable.Range(1, 5), Has.Exactly(5).Items); }
    [Test] public async Task AsyncCollection8() { await Task.Yield(); Assert.That(Enumerable.Range(1, 5), Does.Contain(5)); }
    [Test] public async Task AsyncCollection9() { await Task.Yield(); Assert.That(new[] { "a", "b" }, Does.Contain("a")); }
    [Test] public async Task AsyncCollection10() { await Task.Yield(); Assert.That(new[] { "x", "y" }, Has.Length.EqualTo(2)); }
}

public class AsyncBatchFiveTests
{
    [Test] public async Task AsyncCalc1() { await Task.FromResult(1); Assert.That(new Benchmarks.Shared.AddOperation().Apply(0d, [1d, 2d]), Is.EqualTo(3d)); }
    [Test] public async Task AsyncCalc2() { await Task.FromResult(2); Assert.That(new Benchmarks.Shared.AddOperation().Apply(0d, [2d, 3d]), Is.EqualTo(5d)); }
    [Test] public async Task AsyncCalc3() { await Task.FromResult(3); Assert.That(new Benchmarks.Shared.AddOperation().Apply(0d, [3d, 4d]), Is.EqualTo(7d)); }
    [Test] public async Task AsyncCalc4() { await Task.FromResult(4); Assert.That(new Benchmarks.Shared.AddOperation().Apply(0d, [4d, 5d]), Is.EqualTo(9d)); }
    [Test] public async Task AsyncCalc5() { await Task.FromResult(5); Assert.That(new Benchmarks.Shared.AddOperation().Apply(0d, [5d, 6d]), Is.EqualTo(11d)); }
    [Test] public void AsyncException1() => Assert.ThrowsAsync<InvalidOperationException>(async () => { await Task.Yield(); throw new InvalidOperationException("err"); });
    [Test] public void AsyncException2() => Assert.ThrowsAsync<ArgumentException>(async () => { await Task.Yield(); throw new ArgumentException("arg"); });
    [Test] public async Task AsyncBool1() { await Task.Yield(); Assert.That(true, Is.True); }
    [Test] public async Task AsyncBool2() { await Task.Yield(); Assert.That(false, Is.False); }
    [Test] public async Task AsyncTaskCompleted() { await Task.CompletedTask; Assert.That(99, Is.EqualTo(99)); }
}
