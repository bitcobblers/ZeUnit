using ZeUnit;
using ZeUnit.Assertions;

namespace Benchmarks.ZeUnit.ConcurrencyTests;

public class ConcurrentSuite1 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 1.Is(1); } }
public class ConcurrentSuite2 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 2.Is(2); } }
public class ConcurrentSuite3 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 3.Is(3); } }
public class ConcurrentSuite4 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 4.Is(4); } }
public class ConcurrentSuite5 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 5.Is(5); } }
public class ConcurrentSuite6 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 6.Is(6); } }
public class ConcurrentSuite7 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 7.Is(7); } }
public class ConcurrentSuite8 { public async Task<Fact> RunAsync() { await Task.Delay(25); return 8.Is(8); } }
