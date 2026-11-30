using Benchmarks.Shared;
using FakeItEasy;
using NUnit.Framework;

namespace Benchmarks.NUnit.MockingTests;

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
        Assert.That(sut.DoWorkAdd(add), Is.EqualTo(expected));
    }

    [Test] public void MockHappy1() => AssertWork(1, 2);
    [Test] public void MockHappy2() => AssertWork(2, 3);
    [Test] public void MockHappy3() => AssertWork(3, 4);
    [Test] public void MockHappy4() => AssertWork(4, 5);
    [Test] public void MockHappy5() => AssertWork(5, 6);
    [Test] public void MockHappy6() => AssertWork(6, 7);
    [Test] public void MockHappy7() => AssertWork(7, 8);
    [Test] public void MockHappy8() => AssertWork(8, 9);
    [Test] public void MockHappy9() => AssertWork(9, 10);
    [Test] public void MockHappy10() => AssertWork(10, 11);
    [Test] public void MockHappy11() => AssertWork(11, 12);
    [Test] public void MockHappy12() => AssertWork(12, 13);
    [Test] public void MockHappy13() => AssertWork(13, 14);
    [Test] public void MockHappy14() => AssertWork(14, 15);
    [Test] public void MockHappy15() => AssertWork(15, 16);
    [Test] public void MockHappy16() => AssertWork(16, 17);
    [Test] public void MockHappy17() => AssertWork(17, 18);
    [Test] public void MockHappy18() => AssertWork(18, 19);
    [Test] public void MockHappy19() => AssertWork(19, 20);
    [Test] public void MockHappy20() => Assert.That(new SystemUnderTest(_fake.FakedObject).DoWork(), Is.EqualTo(1));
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

    [Test] public void MockThrow1() => AssertThrows(1);
    [Test] public void MockThrow2() => AssertThrows(2);
    [Test] public void MockThrow3() => AssertThrows(3);
    [Test] public void MockThrow4() => AssertThrows(4);
    [Test] public void MockThrow5() => AssertThrows(5);
    [Test] public void MockThrow6() => AssertThrows(6);
    [Test] public void MockThrow7() => AssertThrows(7);
    [Test] public void MockThrow8() => AssertThrows(8);
    [Test] public void MockThrow9() => AssertThrows(9);
    [Test] public void MockThrow10() => AssertThrows(10);
    [Test] public void MockThrow11() => AssertThrows(11);
    [Test] public void MockThrow12() => AssertThrows(12);
    [Test] public void MockThrow13() => AssertThrows(13);
    [Test] public void MockThrow14() => AssertThrows(14);
    [Test] public void MockThrow15() => AssertThrows(15);
    [Test] public void MockThrow16() => AssertThrows(16);
    [Test] public void MockThrow17() => AssertThrows(17);
    [Test] public void MockThrow18() => AssertThrows(18);
    [Test] public void MockThrow19() => AssertThrows(19);
    [Test] public void MockThrow20() => AssertThrows(20);
}
