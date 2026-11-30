namespace ZeUnit;

public class AssertError : ZeAssert
{
    public AssertError(Exception ex)
    {
        Ex = ex;
        this.Message = ex.Message;
        this.Status = ZeStatus.Error;
    }

    public Exception Ex { get; }    
}
