using Xunit;

namespace Benchmarks.XUnit.ConcurrencyTests;

public class ConcurrentSuite1 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(1, 1); } }
public class ConcurrentSuite2 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(2, 2); } }
public class ConcurrentSuite3 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(3, 3); } }
public class ConcurrentSuite4 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(4, 4); } }
public class ConcurrentSuite5 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(5, 5); } }
public class ConcurrentSuite6 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(6, 6); } }
public class ConcurrentSuite7 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(7, 7); } }
public class ConcurrentSuite8 { [Fact] public async Task RunAsync() { await Task.Delay(25); Assert.Equal(8, 8); } }
