namespace ZeUnit;

public record MethodCodeInfo(
        string FileName,
        int LineNumber,
        string Namespace,
        string ClassName,
        string MethodName,
        string Lifestyle,
        string[] Requires);

public class ZeTest
{
    private MethodCodeInfo? codeInfo;
    private Func<MethodCodeInfo?>? codeInfoFactory;

    public string Name { get; set; } = string.Empty;

    public bool Skipped { get; set; } = false;

    public string? SkipReason { get; set; }

    public IZeClassFactory? ClassFactory { get; set; }

    public TypeInfo? Class { get; set; }

    public MethodCodeInfo? CodeInfo
    {
        get
        {
            if (codeInfoFactory is { } factory)
            {
                codeInfo = factory();
                codeInfoFactory = null;
            }

            return codeInfo;
        }
        set
        {
            codeInfo = value;
            codeInfoFactory = null;
        }
    }

    internal void SetCodeInfoFactory(Func<MethodCodeInfo?> factory)
    {
        codeInfoFactory = factory;
        codeInfo = null;
    }

    public MethodInfo? Method { get; set; }

    public Func<object[]>? Arguments { get; set; }

    public string[]? DependsOn { get; set; }
}
