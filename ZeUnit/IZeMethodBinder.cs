// See https://aka.ms/new-console-template for more information
namespace ZeUnit;

public record MethodBinderInfo
{
    private readonly Func<object[]>? argumentsFactory;
    private object[]? arguments;

    public MethodBinderInfo(string key, object[] arguments)
    {
        Key = key;
        this.arguments = arguments;
    }

    public MethodBinderInfo(string key, Func<object[]> argumentsFactory)
    {
        Key = key;
        this.argumentsFactory = argumentsFactory;
    }

    public string Key { get; init; }

    public object[] Arguments
    {
        get => arguments ??= argumentsFactory?.Invoke() ?? Array.Empty<object>();
        init => arguments = value;
    }

    public Func<object[]>? ArgumentsFactory => argumentsFactory;

    public object[] ResolveArguments() => Arguments;

    public void Deconstruct(out string key, out object[] arguments)
    {
        key = Key;
        arguments = Arguments;
    }
}

public interface IZeMethodBinder : IDisposable
{
    IEnumerable<MethodBinderInfo> Get(MethodInfo method);
}
