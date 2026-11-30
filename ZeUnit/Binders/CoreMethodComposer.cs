namespace ZeUnit.Binders;

public class CoreMethodComposer : IZeMethodBinder
{
    private bool disposedValue;

    public IEnumerable<MethodBinderInfo> Get(MethodInfo method)
    {
        yield return new(method.Name, Array.Empty<object>());
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            disposedValue = true;
        }
    }

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}