namespace ZeUnit;

public class AssertPassed : ZeAssert
{
    public static readonly AssertPassed Default = new("Assertion passed.");

    public AssertPassed(string message)
    {
        this.Status = ZeStatus.Passed;
        this.Message = message;
    }
}

public class AssertSkipped : ZeAssert
{
    public AssertSkipped(string message)
    {
        this.Status = ZeStatus.Skipped;
        this.Message = message;
    }
}

public class AssertDeferred : ZeAssert
{
    public AssertDeferred(string message)
    {
        this.Status = ZeStatus.Deferred;
        this.Message = message;
    }
}
