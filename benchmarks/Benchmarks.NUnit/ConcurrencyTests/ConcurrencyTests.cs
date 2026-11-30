using NUnit.Framework;

namespace Benchmarks.NUnit.ConcurrencyTests;

public class ConcurrentSuite1 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(1, Is.EqualTo(1)); } }
public class ConcurrentSuite2 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(2, Is.EqualTo(2)); } }
public class ConcurrentSuite3 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(3, Is.EqualTo(3)); } }
public class ConcurrentSuite4 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(4, Is.EqualTo(4)); } }
public class ConcurrentSuite5 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(5, Is.EqualTo(5)); } }
public class ConcurrentSuite6 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(6, Is.EqualTo(6)); } }
public class ConcurrentSuite7 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(7, Is.EqualTo(7)); } }
public class ConcurrentSuite8 { [Test] public async Task RunAsync() { await Task.Delay(25); Assert.That(8, Is.EqualTo(8)); } }
