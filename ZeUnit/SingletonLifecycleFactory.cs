namespace ZeUnit;

public class SingletonLifecycleFactory : IZeClassFactory
{
    private readonly TypeInfo typeInfo;
    private readonly ComposerClassFactory zeClassComposer;
    private readonly Lock syncRoot = new();
    private object? instance;
    private int disposed;

    public SingletonLifecycleFactory(TypeInfo typeInfo)
        : this(typeInfo, new ComposerClassFactory(typeInfo))
    {
    }

    public SingletonLifecycleFactory(TypeInfo typeInfo, ComposerClassFactory factory)
    {
        this.typeInfo = typeInfo;
        this.zeClassComposer = factory;
    }

    public object Get()
    {
        if (instance != null)
        {
            return instance;
        }

        lock (syncRoot)
        {
            instance ??= TransientLifecycleFactory.CreateInstance(typeInfo, zeClassComposer);
            return instance;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
        {
            return;
        }

        if (instance is IDisposable disposable)
        {
            disposable.Dispose();
        }

        instance = null;
        zeClassComposer.Dispose();
    }
}
