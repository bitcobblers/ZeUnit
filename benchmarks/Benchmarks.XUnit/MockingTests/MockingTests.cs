using Benchmarks.Shared;
using FakeItEasy;
using Xunit;

namespace Benchmarks.XUnit.MockingTests;

public class HappyMockSuite
{
    private readonly Fake<IFakeService> _fake;

    public HappyMockSuite()
    {
        _fake = new Fake<IFakeService>();
        _fake.CallsTo(x => x.GetOne()).Returns(1);
    }

    private void AssertWork(int add, int expected)
    {
        var sut = new SystemUnderTest(_fake.FakedObject);
        Assert.Equal(expected, sut.DoWorkAdd(add));
    }

    [Fact] public void MockHappy1() => AssertWork(1, 2);
    [Fact] public void MockHappy2() => AssertWork(2, 3);
    [Fact] public void MockHappy3() => AssertWork(3, 4);
    [Fact] public void MockHappy4() => AssertWork(4, 5);
    [Fact] public void MockHappy5() => AssertWork(5, 6);
    [Fact] public void MockHappy6() => AssertWork(6, 7);
    [Fact] public void MockHappy7() => AssertWork(7, 8);
    [Fact] public void MockHappy8() => AssertWork(8, 9);
    [Fact] public void MockHappy9() => AssertWork(9, 10);
    [Fact] public void MockHappy10() => AssertWork(10, 11);
    [Fact] public void MockHappy11() => AssertWork(11, 12);
    [Fact] public void MockHappy12() => AssertWork(12, 13);
    [Fact] public void MockHappy13() => AssertWork(13, 14);
    [Fact] public void MockHappy14() => AssertWork(14, 15);
    [Fact] public void MockHappy15() => AssertWork(15, 16);
    [Fact] public void MockHappy16() => AssertWork(16, 17);
    [Fact] public void MockHappy17() => AssertWork(17, 18);
    [Fact] public void MockHappy18() => AssertWork(18, 19);
    [Fact] public void MockHappy19() => AssertWork(19, 20);
    [Fact] public void MockHappy20() => Assert.Equal(1, new SystemUnderTest(_fake.FakedObject).DoWork());
}

public class ThrowMockSuite
{
    private readonly Fake<IFakeService> _fake = new();

    private void AssertThrows(int arg)
    {
        _fake.CallsTo(x => x.GetOne()).Throws(new InvalidOperationException("boom"));
        var sut = new SystemUnderTest(_fake.FakedObject);
        Assert.Throws<InvalidOperationException>(() => sut.DoWorkAdd(arg));
    }

    [Fact] public void MockThrow1() => AssertThrows(1);
    [Fact] public void MockThrow2() => AssertThrows(2);
    [Fact] public void MockThrow3() => AssertThrows(3);
    [Fact] public void MockThrow4() => AssertThrows(4);
    [Fact] public void MockThrow5() => AssertThrows(5);
    [Fact] public void MockThrow6() => AssertThrows(6);
    [Fact] public void MockThrow7() => AssertThrows(7);
    [Fact] public void MockThrow8() => AssertThrows(8);
    [Fact] public void MockThrow9() => AssertThrows(9);
    [Fact] public void MockThrow10() => AssertThrows(10);
    [Fact] public void MockThrow11() => AssertThrows(11);
    [Fact] public void MockThrow12() => AssertThrows(12);
    [Fact] public void MockThrow13() => AssertThrows(13);
    [Fact] public void MockThrow14() => AssertThrows(14);
    [Fact] public void MockThrow15() => AssertThrows(15);
    [Fact] public void MockThrow16() => AssertThrows(16);
    [Fact] public void MockThrow17() => AssertThrows(17);
    [Fact] public void MockThrow18() => AssertThrows(18);
    [Fact] public void MockThrow19() => AssertThrows(19);
    [Fact] public void MockThrow20() => AssertThrows(20);
}
