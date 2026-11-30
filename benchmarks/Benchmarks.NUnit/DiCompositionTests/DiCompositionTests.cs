using Autofac;
using Benchmarks.Shared;
using FakeItEasy;
using Lamar;
using NUnit.Framework;

namespace Benchmarks.NUnit.DiCompositionTests;

public class LamarDiSuite1
{
    private Container _container = null!;
    private ICalculator Calculator => _container.GetInstance<ICalculator>();
    private ISimpleInjectedService Service => _container.GetInstance<ISimpleInjectedService>();

    [OneTimeSetUp]
    public void OneTimeSetUp() => _container = new Container(new CalculatorRegistry());

    [OneTimeTearDown]
    public void OneTimeTearDown() => _container.Dispose();

    [Test] public void DiTest1() => Assert.That(Calculator.Apply<AddOperation>(1d, 2d).Value, Is.EqualTo(3d));
    [Test] public void DiTest2() => Assert.That(Calculator.Apply<AddOperation>(3d, 4d).Value, Is.EqualTo(7d));
    [Test] public void DiTest3() => Assert.That(Calculator.Apply<AddOperation>(5d, 6d).Value, Is.EqualTo(11d));
    [Test] public void DiTest4() => Assert.That(Calculator.Apply<AddOperation>(10d).Apply<SubtractOperation>(4d).Value, Is.EqualTo(6d));
    [Test] public void DiTest5() => Assert.That(Service.Test(), Is.EqualTo("Lamar"));
    [Test] public void DiTest6() { var calc = Calculator; Assert.That(calc, Is.Not.Null); Assert.That(calc, Is.InstanceOf<Calculator>()); }
    [Test] public void DiTest7() { var svc = Service; Assert.That(svc, Is.Not.Null); Assert.That(svc, Is.InstanceOf<SimpleInjectedService>()); }
    [Test] public void DiTest8() => Assert.That(Calculator.Apply<AddOperation>(100d).Value, Is.EqualTo(100d));
    [Test] public void DiTest9() => Assert.That(Calculator.Apply<AddOperation>(0d).Value, Is.EqualTo(0d));
    [Test] public void DiTest10() => Assert.That(Service.Test() == "Lamar", Is.True);
}

public class LamarDiSuite2
{
    private Container _container = null!;
    private ICalculator Calculator => _container.GetInstance<ICalculator>();
    private ISimpleInjectedService Service => _container.GetInstance<ISimpleInjectedService>();

    [OneTimeSetUp]
    public void OneTimeSetUp() => _container = new Container(new CalculatorRegistry());

    [OneTimeTearDown]
    public void OneTimeTearDown() => _container.Dispose();

    [Test] public void DiTest1() => Assert.That(Calculator.Apply<AddOperation>(2d, 5d).Value, Is.EqualTo(7d));
    [Test] public void DiTest2() => Assert.That(Calculator.Apply<AddOperation>(8d, 9d).Value, Is.EqualTo(17d));
    [Test] public void DiTest3() => Assert.That(Calculator.Apply<AddOperation>(10d, 20d).Value, Is.EqualTo(30d));
    [Test] public void DiTest4() => Assert.That(Calculator.Apply<AddOperation>(50d).Apply<SubtractOperation>(15d).Value, Is.EqualTo(35d));
    [Test] public void DiTest5() => Assert.That(Service.Test(), Is.EqualTo("Lamar"));
    [Test] public void DiTest6() => Assert.That(Calculator, Is.Not.Null);
    [Test] public void DiTest7() => Assert.That(Service, Is.Not.Null);
    [Test] public void DiTest8() => Assert.That(Calculator.Apply<AddOperation>(1d, 1d, 1d).Value, Is.EqualTo(3d));
    [Test] public void DiTest9() => Assert.That(Calculator.Apply<AddOperation>(2d, 2d, 2d).Value, Is.EqualTo(6d));
    [Test] public void DiTest10() => Assert.That(Service.Test(), Does.StartWith("Lam"));
}

public class AutofacPartialDiSuite1
{
    private Autofac.IContainer _container = null!;
    private Func<ISimpleInjectedDependency, ISimpleInjectedService> _factory = null!;
    private Fake<ISimpleInjectedDependency> _fake = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule<SimpleServiceInjectionModule>();
        _container = builder.Build();
        _factory = _container.Resolve<Func<ISimpleInjectedDependency, ISimpleInjectedService>>();
        _fake = new Fake<ISimpleInjectedDependency>();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown() => _container.Dispose();

    [Test] public void PartialTest1() => Run("v1");
    [Test] public void PartialTest2() => Run("v2");
    [Test] public void PartialTest3() => Run("v3");
    [Test] public void PartialTest4() => Run("v4");
    [Test] public void PartialTest5() => Run("v5");
    [Test] public void PartialTest6() => Run("v6");
    [Test] public void PartialTest7() => Run("v7");
    [Test] public void PartialTest8() => Run("v8");
    [Test] public void PartialTest9() => Run("v9");
    [Test] public void PartialTest10() => Run("v10");

    private void Run(string expected)
    {
        _fake.CallsTo(d => d.Value()).Returns(expected);
        Assert.That(_factory(_fake.FakedObject).Test(), Is.EqualTo(expected));
    }
}

public class AutofacPartialDiSuite2
{
    private Autofac.IContainer _container = null!;
    private Func<ISimpleInjectedDependency, ISimpleInjectedService> _factory = null!;
    private Fake<ISimpleInjectedDependency> _fake = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule<SimpleServiceInjectionModule>();
        _container = builder.Build();
        _factory = _container.Resolve<Func<ISimpleInjectedDependency, ISimpleInjectedService>>();
        _fake = new Fake<ISimpleInjectedDependency>();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown() => _container.Dispose();

    [Test] public void PartialTest1() => Run("a1");
    [Test] public void PartialTest2() => Run("a2");
    [Test] public void PartialTest3() => Run("a3");
    [Test] public void PartialTest4() => Run("a4");
    [Test] public void PartialTest5() => Run("a5");
    [Test] public void PartialTest6() => Run("a6");
    [Test] public void PartialTest7() => Run("a7");
    [Test] public void PartialTest8() => Run("a8");
    [Test] public void PartialTest9() => Run("a9");
    [Test] public void PartialTest10() => Run("a10");

    private void Run(string expected)
    {
        _fake.CallsTo(d => d.Value()).Returns(expected);
        Assert.That(_factory(_fake.FakedObject).Test(), Is.EqualTo(expected));
    }
}
