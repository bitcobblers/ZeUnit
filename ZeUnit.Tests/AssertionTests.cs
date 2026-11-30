using ZeUnit.Assertions;

namespace ZeUnit.Tests;

public class AssertionTests
{
    public Fact FalseAssertionPassesWhenValueIsFalse()
    {
        return false.False();
    }

    public Fact FalseAssertionFailsWhenValueIsTrue()
    {
        var result = true.False("custom false failure");
        var assertion = result.FirstOrDefault();

        return (result.State == ZeStatus.Failed
            && assertion is AssertFailed
            && assertion.Message == "custom false failure",
            $"Expected AssertFailed with custom message, got {result.State}: {assertion?.Message}");
    }

    public Fact IsTypePreservesTypedFluentChainAndPriorAssertions()
    {
        object value = "zeunit";
        var fact = value.IsNotNull().IsType<string>().Is("zeunit");

        return (fact.State == ZeStatus.Passed && fact.Count() == 3,
            $"Expected 3 passing assertions in fluent chain, got {fact.Count()} ({fact.State})");
    }

    public Fact IsTypeMismatchFailsCleanlyWithoutThrowing()
    {
        object? missing = null;
        var fact = missing.IsType<string>();

        return (fact.State == ZeStatus.Failed && fact.First() is AssertFailed,
            $"Expected Failed on null IsType<string>(), got {fact.State}");
    }

    public Fact EqualsValueIsHandlesNullExpectedAndNullActual()
    {
        var bothNull = new Fact<string?>(null).Is(null);
        var actualNonNullExpectedNull = "abc".Is(null!);

        return (bothNull.State == ZeStatus.Passed && actualNonNullExpectedNull.State == ZeStatus.Failed,
            $"bothNull={bothNull.State}, nonNullVsNull={actualNonNullExpectedNull.State}");
    }

    public Fact IsThrownFailsWhenNoExceptionIsThrown()
    {
        var fact = Is<Exception>.Thrown(() => { });
        var first = fact.FirstOrDefault();

        return (fact.State == ZeStatus.Failed && first is AssertFailed,
            $"Expected Failed when no exception was thrown, got {fact.State}: {first?.Message}");
    }
}
