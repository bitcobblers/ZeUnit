using Benchmarks.Shared;
using FakeItEasy;
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Autofac;
using ZeUnit.FakeItEasy;
using ZeUnit.Lamar;

namespace Benchmarks.ZeUnit.DiCompositionTests;

[LamarContainer(typeof(CalculatorRegistry))]
public class LamarDiSuite1(ICalculator calculator, ISimpleInjectedService service)
{
    public Fact DiTest1() => calculator.Apply<AddOperation>(1d, 2d).Value!.Value.Is(3d);
    public Fact DiTest2() => calculator.Apply<AddOperation>(3d, 4d).Value!.Value.Is(7d);
    public Fact DiTest3() => calculator.Apply<AddOperation>(5d, 6d).Value!.Value.Is(11d);
    public Fact DiTest4() => calculator.Apply<AddOperation>(10d).Apply<SubtractOperation>(4d).Value!.Value.Is(6d);
    public Fact DiTest5() => service.Test().Is("Lamar");
    public Fact DiTest6() => calculator.IsNotNull().IsType<Calculator>();
    public Fact DiTest7() => service.IsNotNull().IsType<SimpleInjectedService>();
    public Fact DiTest8() => calculator.Apply<AddOperation>(100d).Value!.Value.Is(100d);
    public Fact DiTest9() => calculator.Apply<AddOperation>(0d).Value!.Value.Is(0d);
    public Fact DiTest10() => (service.Test() == "Lamar").True();
}

[LamarContainer(typeof(CalculatorRegistry))]
public class LamarDiSuite2(ICalculator calculator, ISimpleInjectedService service)
{
    public Fact DiTest1() => calculator.Apply<AddOperation>(2d, 5d).Value!.Value.Is(7d);
    public Fact DiTest2() => calculator.Apply<AddOperation>(8d, 9d).Value!.Value.Is(17d);
    public Fact DiTest3() => calculator.Apply<AddOperation>(10d, 20d).Value!.Value.Is(30d);
    public Fact DiTest4() => calculator.Apply<AddOperation>(50d).Apply<SubtractOperation>(15d).Value!.Value.Is(35d);
    public Fact DiTest5() => service.Test().Is("Lamar");
    public Fact DiTest6() => calculator.IsNotNull();
    public Fact DiTest7() => service.IsNotNull();
    public Fact DiTest8() => calculator.Apply<AddOperation>(1d, 1d, 1d).Value!.Value.Is(3d);
    public Fact DiTest9() => calculator.Apply<AddOperation>(2d, 2d, 2d).Value!.Value.Is(6d);
    public Fact DiTest10() => service.Test().StartsWithText("Lam");
}

[Fakes]
[AutofacModule<SimpleServiceInjectionModule>]
public class AutofacPartialDiSuite1(
    Func<ISimpleInjectedDependency, ISimpleInjectedService> factory,
    Fake<ISimpleInjectedDependency> dependencyFake)
{
    public Fact PartialTest1() => Run("v1");
    public Fact PartialTest2() => Run("v2");
    public Fact PartialTest3() => Run("v3");
    public Fact PartialTest4() => Run("v4");
    public Fact PartialTest5() => Run("v5");
    public Fact PartialTest6() => Run("v6");
    public Fact PartialTest7() => Run("v7");
    public Fact PartialTest8() => Run("v8");
    public Fact PartialTest9() => Run("v9");
    public Fact PartialTest10() => Run("v10");

    private Fact Run(string expected)
    {
        dependencyFake.CallsTo(d => d.Value()).Returns(expected);
        return factory(dependencyFake.FakedObject).Test().Is(expected);
    }
}

[Fakes]
[AutofacModule<SimpleServiceInjectionModule>]
public class AutofacPartialDiSuite2(
    Func<ISimpleInjectedDependency, ISimpleInjectedService> factory,
    Fake<ISimpleInjectedDependency> dependencyFake)
{
    public Fact PartialTest1() => Run("a1");
    public Fact PartialTest2() => Run("a2");
    public Fact PartialTest3() => Run("a3");
    public Fact PartialTest4() => Run("a4");
    public Fact PartialTest5() => Run("a5");
    public Fact PartialTest6() => Run("a6");
    public Fact PartialTest7() => Run("a7");
    public Fact PartialTest8() => Run("a8");
    public Fact PartialTest9() => Run("a9");
    public Fact PartialTest10() => Run("a10");

    private Fact Run(string expected)
    {
        dependencyFake.CallsTo(d => d.Value()).Returns(expected);
        return factory(dependencyFake.FakedObject).Test().Is(expected);
    }
}
