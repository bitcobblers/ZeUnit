using Benchmarks.Shared;
using FakeItEasy;
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.FakeItEasy;

namespace Benchmarks.ZeUnit.MockingTests;

public class HappyFakeAttribute : FakeAttribute<HappyFakeAttribute, IFakeService>
{
    protected override Fake<IFakeService> Build(Fake<IFakeService> fake)
    {
        fake.CallsTo(x => x.GetOne()).Returns(1);
        return fake;
    }
}

[HappyFake]
public class HappyMockSuite(Fake<IFakeService> fake)
{
    private Fact AssertWork(int add, int expected)
    {
        var sut = new SystemUnderTest(fake.FakedObject);
        return sut.DoWorkAdd(add).Is(expected);
    }

    public Fact MockHappy1() => AssertWork(1, 2);
    public Fact MockHappy2() => AssertWork(2, 3);
    public Fact MockHappy3() => AssertWork(3, 4);
    public Fact MockHappy4() => AssertWork(4, 5);
    public Fact MockHappy5() => AssertWork(5, 6);
    public Fact MockHappy6() => AssertWork(6, 7);
    public Fact MockHappy7() => AssertWork(7, 8);
    public Fact MockHappy8() => AssertWork(8, 9);
    public Fact MockHappy9() => AssertWork(9, 10);
    public Fact MockHappy10() => AssertWork(10, 11);
    public Fact MockHappy11() => AssertWork(11, 12);
    public Fact MockHappy12() => AssertWork(12, 13);
    public Fact MockHappy13() => AssertWork(13, 14);
    public Fact MockHappy14() => AssertWork(14, 15);
    public Fact MockHappy15() => AssertWork(15, 16);
    public Fact MockHappy16() => AssertWork(16, 17);
    public Fact MockHappy17() => AssertWork(17, 18);
    public Fact MockHappy18() => AssertWork(18, 19);
    public Fact MockHappy19() => AssertWork(19, 20);
    public Fact MockHappy20() => new SystemUnderTest(fake.FakedObject).DoWork().Is(1);
}

[Fakes]
public class ThrowMockSuite(Fake<IFakeService> fake)
{
    private Fact AssertThrows(int arg)
    {
        fake.CallsTo(x => x.GetOne()).Throws(new InvalidOperationException("boom"));
        var sut = new SystemUnderTest(fake.FakedObject);
        return Is<InvalidOperationException>.Thrown(sut.DoWorkAdd, arg);
    }

    public Fact MockThrow1() => AssertThrows(1);
    public Fact MockThrow2() => AssertThrows(2);
    public Fact MockThrow3() => AssertThrows(3);
    public Fact MockThrow4() => AssertThrows(4);
    public Fact MockThrow5() => AssertThrows(5);
    public Fact MockThrow6() => AssertThrows(6);
    public Fact MockThrow7() => AssertThrows(7);
    public Fact MockThrow8() => AssertThrows(8);
    public Fact MockThrow9() => AssertThrows(9);
    public Fact MockThrow10() => AssertThrows(10);
    public Fact MockThrow11() => AssertThrows(11);
    public Fact MockThrow12() => AssertThrows(12);
    public Fact MockThrow13() => AssertThrows(13);
    public Fact MockThrow14() => AssertThrows(14);
    public Fact MockThrow15() => AssertThrows(15);
    public Fact MockThrow16() => AssertThrows(16);
    public Fact MockThrow17() => AssertThrows(17);
    public Fact MockThrow18() => AssertThrows(18);
    public Fact MockThrow19() => AssertThrows(19);
    public Fact MockThrow20() => AssertThrows(20);
}
