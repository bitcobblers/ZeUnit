using Autofac;
using Benchmarks.Shared;
using FakeItEasy;
using Lamar;
using Xunit;

namespace Benchmarks.XUnit.DiCompositionTests;

public sealed class LamarCalculatorFixture : IDisposable
{
    public Container Container { get; } = new(new CalculatorRegistry());
    public ICalculator Calculator => Container.GetInstance<ICalculator>();
    public ISimpleInjectedService Service => Container.GetInstance<ISimpleInjectedService>();
    public void Dispose() => Container.Dispose();
}

public class LamarDiSuite1(LamarCalculatorFixture fixture) : IClassFixture<LamarCalculatorFixture>
{
    [Fact] public void DiTest1() => Assert.Equal(3d, fixture.Calculator.Apply<AddOperation>(1d, 2d).Value);
    [Fact] public void DiTest2() => Assert.Equal(7d, fixture.Calculator.Apply<AddOperation>(3d, 4d).Value);
    [Fact] public void DiTest3() => Assert.Equal(11d, fixture.Calculator.Apply<AddOperation>(5d, 6d).Value);
    [Fact] public void DiTest4() => Assert.Equal(6d, fixture.Calculator.Apply<AddOperation>(10d).Apply<SubtractOperation>(4d).Value);
    [Fact] public void DiTest5() => Assert.Equal("Lamar", fixture.Service.Test());
    [Fact] public void DiTest6() { Assert.NotNull(fixture.Calculator); Assert.IsType<Calculator>(fixture.Calculator); }
    [Fact] public void DiTest7() { Assert.NotNull(fixture.Service); Assert.IsType<SimpleInjectedService>(fixture.Service); }
    [Fact] public void DiTest8() => Assert.Equal(100d, fixture.Calculator.Apply<AddOperation>(100d).Value);
    [Fact] public void DiTest9() => Assert.Equal(0d, fixture.Calculator.Apply<AddOperation>(0d).Value);
    [Fact] public void DiTest10() => Assert.True(fixture.Service.Test() == "Lamar");
}

public class LamarDiSuite2(LamarCalculatorFixture fixture) : IClassFixture<LamarCalculatorFixture>
{
    [Fact] public void DiTest1() => Assert.Equal(7d, fixture.Calculator.Apply<AddOperation>(2d, 5d).Value);
    [Fact] public void DiTest2() => Assert.Equal(17d, fixture.Calculator.Apply<AddOperation>(8d, 9d).Value);
    [Fact] public void DiTest3() => Assert.Equal(30d, fixture.Calculator.Apply<AddOperation>(10d, 20d).Value);
    [Fact] public void DiTest4() => Assert.Equal(35d, fixture.Calculator.Apply<AddOperation>(50d).Apply<SubtractOperation>(15d).Value);
    [Fact] public void DiTest5() => Assert.Equal("Lamar", fixture.Service.Test());
    [Fact] public void DiTest6() => Assert.NotNull(fixture.Calculator);
    [Fact] public void DiTest7() => Assert.NotNull(fixture.Service);
    [Fact] public void DiTest8() => Assert.Equal(3d, fixture.Calculator.Apply<AddOperation>(1d, 1d, 1d).Value);
    [Fact] public void DiTest9() => Assert.Equal(6d, fixture.Calculator.Apply<AddOperation>(2d, 2d, 2d).Value);
    [Fact] public void DiTest10() => Assert.StartsWith("Lam", fixture.Service.Test());
}

public sealed class AutofacPartialFixture : IDisposable
{
    public Autofac.IContainer Container { get; }
    public Func<ISimpleInjectedDependency, ISimpleInjectedService> Factory { get; }

    public AutofacPartialFixture()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule<SimpleServiceInjectionModule>();
        Container = builder.Build();
        Factory = Container.Resolve<Func<ISimpleInjectedDependency, ISimpleInjectedService>>();
    }

    public void Dispose() => Container.Dispose();
}

public class AutofacPartialDiSuite1(AutofacPartialFixture fixture) : IClassFixture<AutofacPartialFixture>
{
    private readonly Fake<ISimpleInjectedDependency> _fake = new();

    [Fact] public void PartialTest1() => Run("v1");
    [Fact] public void PartialTest2() => Run("v2");
    [Fact] public void PartialTest3() => Run("v3");
    [Fact] public void PartialTest4() => Run("v4");
    [Fact] public void PartialTest5() => Run("v5");
    [Fact] public void PartialTest6() => Run("v6");
    [Fact] public void PartialTest7() => Run("v7");
    [Fact] public void PartialTest8() => Run("v8");
    [Fact] public void PartialTest9() => Run("v9");
    [Fact] public void PartialTest10() => Run("v10");

    private void Run(string expected)
    {
        _fake.CallsTo(d => d.Value()).Returns(expected);
        Assert.Equal(expected, fixture.Factory(_fake.FakedObject).Test());
    }
}

public class AutofacPartialDiSuite2(AutofacPartialFixture fixture) : IClassFixture<AutofacPartialFixture>
{
    private readonly Fake<ISimpleInjectedDependency> _fake = new();

    [Fact] public void PartialTest1() => Run("a1");
    [Fact] public void PartialTest2() => Run("a2");
    [Fact] public void PartialTest3() => Run("a3");
    [Fact] public void PartialTest4() => Run("a4");
    [Fact] public void PartialTest5() => Run("a5");
    [Fact] public void PartialTest6() => Run("a6");
    [Fact] public void PartialTest7() => Run("a7");
    [Fact] public void PartialTest8() => Run("a8");
    [Fact] public void PartialTest9() => Run("a9");
    [Fact] public void PartialTest10() => Run("a10");

    private void Run(string expected)
    {
        _fake.CallsTo(d => d.Value()).Returns(expected);
        Assert.Equal(expected, fixture.Factory(_fake.FakedObject).Test());
    }
}
