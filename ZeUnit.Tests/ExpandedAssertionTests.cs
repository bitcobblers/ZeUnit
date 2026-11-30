using ZeUnit.Assertions;

namespace ZeUnit.Tests;

public class ExpandedAssertionTests
{
    public Fact IsNotPassesOnMismatchAndFailsOnMatch()
    {
        var pass = 10.IsNot(20);
        var fail = 10.IsNot(10);
        var nullSafe = new Fact<string?>(null).IsNot("abc");

        return (pass.State == ZeStatus.Passed
            && fail.State == ZeStatus.Failed
            && nullSafe.State == ZeStatus.Passed,
            $"pass={pass.State}, fail={fail.State}, nullSafe={nullSafe.State}");
    }

    public Fact ComparableAssertionsValidateBoundsAndChaining()
    {
        var chain = 15
            .IsGreaterThan(10)
            .IsGreaterThanOrEqualTo(15)
            .IsLessThan(20)
            .IsLessThanOrEqualTo(15)
            .IsBetween(10, 20);

        var outOfRange = 5.IsBetween(10, 20);

        return (chain.State == ZeStatus.Passed && chain.Count() == 5 && outOfRange.State == ZeStatus.Failed,
            $"chain={chain.State}({chain.Count()}), outOfRange={outOfRange.State}");
    }

    public Fact StringAssertionsValidateContentPatternAndNullOrEmpty()
    {
        var chain = "ZeUnit Framework"
            .StartsWithText("zeunit", StringComparison.OrdinalIgnoreCase)
            .ContainsText("Framework")
            .EndsWithText("work")
            .MatchesRegex(@"^ZeUnit\s+\w+$");

        var emptyOk = ((string?)"").IsEmptyOrNull();
        var whiteOk = ((string?)"   ").IsWhiteSpaceOrNull();
        var nonEmptyFail = "abc".IsEmptyOrNull();

        return (chain.State == ZeStatus.Passed
            && chain.Count() == 4
            && emptyOk.State == ZeStatus.Passed
            && whiteOk.State == ZeStatus.Passed
            && nonEmptyFail.State == ZeStatus.Failed,
            $"chain={chain.State}({chain.Count()}), empty={emptyOk.State}, white={whiteOk.State}, nonEmptyFail={nonEmptyFail.State}");
    }

    public Fact EnumerableAssertionsValidateCountMembershipAndSequence()
    {
        IEnumerable<int> items = [1, 2, 3];
        var chain = items
            .IsNotEmpty()
            .HasCount(3)
            .HasItem(2)
            .SequenceIs([1, 2, 3]);

        IEnumerable<int> empty = [];
        var emptyFact = empty.IsEmpty();

        return (chain.State == ZeStatus.Passed && chain.Count() == 4 && emptyFact.State == ZeStatus.Passed,
            $"chain={chain.State}({chain.Count()}), empty={emptyFact.State}");
    }

    public async Task<Fact> ThrownAsyncHandlesMatchingWrongAndMissingExceptions()
    {
        var matched = await Is<InvalidOperationException>.ThrownAsync(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException("expected async boom");
        });

        var wrongType = await Is<ArgumentException>.ThrownAsync(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException("wrong type");
        });

        var noneThrown = await Is<Exception>.ThrownAsync(async () =>
        {
            await Task.Yield();
        });

        var ok = matched.State == ZeStatus.Passed
            && wrongType.State == ZeStatus.Error
            && noneThrown.State == ZeStatus.Failed;

        return (ok, $"matched={matched.State}, wrongType={wrongType.State}, noneThrown={noneThrown.State}");
    }
}
