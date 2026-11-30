using System.Runtime.CompilerServices;

namespace ZeUnit;

public class Fact : IEnumerable<ZeAssert>
{
    public static readonly Fact Passed = new(isShared: true, passedCount: 1);

    private readonly object? actual;
    private readonly bool isShared;
    private List<ZeAssert>? assertions;
    private int passedCount;
    private ZeStatus state = ZeStatus.Passed;

    public Fact()
    {
    }

    public Fact(object? actual)
    {
        this.actual = actual;
    }

    protected Fact(bool isShared, int passedCount)
    {
        this.isShared = isShared;
        this.passedCount = passedCount;
    }

    public Fact(IEnumerable<ZeAssert> assertions)
    {
        AddRange(assertions);
    }

    public Fact(object? actual, IEnumerable<ZeAssert> assertions) : this(actual)
    {
        AddRange(assertions);
    }

    protected Fact(Fact source)
    {
        Duration = source.Duration;
        passedCount = source.passedCount;
        state = source.state;
        if (source.assertions is { Count: > 0 } existing)
        {
            assertions = new List<ZeAssert>(existing);
        }
    }

    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(0);

    public ZeStatus State => state;

    public virtual object? Actual => actual;

    internal bool IsShared => isShared;

    internal int PassedCount => passedCount;

    internal bool HasCustomAssertions => assertions is { Count: > 0 };

    public Fact Assert(ZeAssert assertion)
    {
        if (assertion is AssertPassed && ReferenceEquals(assertion, AssertPassed.Default) && !isShared)
        {
            passedCount++;
            return this;
        }

        assertions ??= new List<ZeAssert>(2);
        assertions.Add(assertion);
        UpdateState(assertion.Status);
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Fact RecordPass()
    {
        if (!isShared)
        {
            passedCount++;
            return this;
        }

        return new Fact(isShared: false, passedCount: passedCount + 1);
    }

    internal Fact WithDuration(TimeSpan duration)
    {
        if (!isShared)
        {
            Duration = duration;
            return this;
        }

        if (assertions is null)
        {
            return new Fact(isShared: false, passedCount: passedCount) { Duration = duration };
        }

        var copy = new Fact(this) { Duration = duration };
        return copy;
    }

    private void AddRange(IEnumerable<ZeAssert>? items)
    {
        if (items is null)
        {
            return;
        }

        if (items is Fact other && other.assertions is null)
        {
            passedCount += other.passedCount;
            UpdateState(other.state);
            return;
        }

        foreach (var item in items)
        {
            Assert(item);
        }
    }

    private void UpdateState(ZeStatus next)
    {
        if (next == ZeStatus.Error)
        {
            state = ZeStatus.Error;
        }
        else if (next == ZeStatus.Failed && state != ZeStatus.Error)
        {
            state = ZeStatus.Failed;
        }
        else if (next == ZeStatus.Deferred && state is not (ZeStatus.Error or ZeStatus.Failed))
        {
            state = ZeStatus.Deferred;
        }
        else if (next == ZeStatus.Skipped && state == ZeStatus.Passed)
        {
            state = ZeStatus.Skipped;
        }
    }

    public IEnumerator<ZeAssert> GetEnumerator()
    {
        for (var i = 0; i < passedCount; i++)
        {
            yield return AssertPassed.Default;
        }

        if (assertions is not null)
        {
            foreach (var assertion in assertions)
            {
                yield return assertion;
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public static implicit operator Fact(bool fact) =>
        fact
            ? Passed
            : new Fact<bool>(false).Assert(new AssertFailed($"Expected ['true'] Got: ['{fact}']"));

    public static implicit operator Fact((bool Outcome, string Message) fact) =>
        new Fact<bool>(fact.Outcome).Assert(fact.Outcome
            ? new AssertPassed(fact.Message)
            : new AssertFailed(fact.Message));
}

public sealed class Fact<TType> : Fact
{
    internal static readonly Fact<TType> PassedNull = new(default!, isShared: true, passedCount: 1);

    private readonly TType value;

    public Fact(TType actual)
    {
        value = actual;
    }

    internal Fact(TType actual, bool isShared, int passedCount) : base(isShared, passedCount)
    {
        value = actual;
    }

    internal Fact(TType actual, Fact source) : base(source)
    {
        value = actual;
    }

    public Fact(TType actual, IEnumerable<ZeAssert> assertions)
    {
        value = actual;
        if (assertions is Fact other && !other.HasCustomAssertions)
        {
            for (var i = 0; i < other.PassedCount; i++)
            {
                RecordPass();
            }
        }
        else if (assertions is not null)
        {
            foreach (var item in assertions)
            {
                Assert(item);
            }
        }
    }

    public TType Value => value;

    public override object? Actual => value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Fact<TType> RecordPassTyped()
    {
        if (!IsShared)
        {
            RecordPass();
            return this;
        }

        return new Fact<TType>(value, isShared: false, passedCount: PassedCount + 1);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal Fact<TType> RecordFail(ZeAssert failure)
    {
        if (!IsShared)
        {
            Assert(failure);
            return this;
        }

        var copy = new Fact<TType>(value, this);
        copy.Assert(failure);
        return copy;
    }
}
