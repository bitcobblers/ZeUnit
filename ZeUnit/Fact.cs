namespace ZeUnit;

public class Fact : IEnumerable<ZeAssert>
{
    private readonly List<ZeAssert> assertions = new();

    public Fact()
    {
    }

    public Fact(object? actual)
    {
        Actual = actual;
    }

    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(0);

    public Fact(IEnumerable<ZeAssert> assertions)
    {
        if (assertions != null)
        {
            this.assertions.AddRange(assertions);
        }
    }

    public Fact(object? actual, IEnumerable<ZeAssert> assertions) : this(actual)
    {
        this.assertions.AddRange(assertions);
    }

    public ZeStatus State
    {
        get
        {
            var state = ZeStatus.Passed;
            foreach (var current in assertions)
            {
                if (current.Status == ZeStatus.Error)
                {
                    return ZeStatus.Error;
                }

                if (current.Status == ZeStatus.Failed)
                {
                    state = ZeStatus.Failed;
                }
                else if (current.Status == ZeStatus.Deferred && state != ZeStatus.Failed)
                {
                    state = ZeStatus.Deferred;
                }
                else if (current.Status == ZeStatus.Skipped && state == ZeStatus.Passed)
                {
                    state = ZeStatus.Skipped;
                }
            }

            return state;
        }
    }

    public object? Actual { get; }

    public Fact Assert(ZeAssert assertion)
    {
        assertions.Add(assertion);
        return this;
    }

    public IEnumerator<ZeAssert> GetEnumerator() => assertions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => assertions.GetEnumerator();

    public static implicit operator Fact(bool fact) => (fact, $"Expected ['true'] Got: ['{fact}']");
    public static implicit operator Fact((bool Outcome, string Message) fact) => 
        new Fact<bool>(fact.Outcome).Assert(fact.Outcome
            ? new AssertPassed(fact.Message)
            : new AssertFailed(fact.Message));
}

public class Fact<TType> : Fact
{
    public Fact(TType actual) : base(actual) { }

    public Fact(TType actual, IEnumerable<ZeAssert> assertions) : base(actual, assertions) { }

    public TType Value => (TType)Actual!;
}
