namespace ZeUnit.Binders;

using ZeUnit.Binders.FileLoaders;

public class LoadFileMethodComposer : IZeMethodBinder
{
    private bool disposedValue;
    private readonly LoadFileAttribute attribute;
    private static readonly IZeFileLoader[] Loaders =
    [
        new StreamFileLoader(),
        new FileStreamFileLoader(),
        new ByteArrayFileLoader(),
        new StringFileLoader(),
        new XDocumentFileLoader(),
        new JsonObjectFileLoader(),
        new DeserializeXmlLoad(),
        new DeserializeJsonLoad(),
    ];
    private static readonly NullFileLoader NullLoader = new();

    public LoadFileMethodComposer(ZeBinderAttribute attribute)
    {
        this.attribute = (LoadFileAttribute)attribute;
    }

    public IEnumerable<MethodBinderInfo> Get(MethodInfo method)
    {
        var parameterTypes = method.GetParameters()
            .Select(n => n.ParameterType)
            .ToArray();

        var fileNames = attribute.FileNames;
        var baseDir = Environment.CurrentDirectory;
        var key = fileNames.Length > 0
            ? string.Join(",", fileNames.Select(Path.GetFileName))
            : "File";

        yield return new MethodBinderInfo(key, () => LoadArguments(fileNames, parameterTypes, baseDir));
    }

    private static object[] LoadArguments(string[] fileNames, Type[] parameterTypes, string baseDir)
    {
        var count = Math.Min(fileNames.Length, parameterTypes.Length);
        var result = new object[count];
        for (var i = 0; i < count; i++)
        {
            var resolvedPath = Path.IsPathRooted(fileNames[i])
                ? fileNames[i]
                : Path.GetFullPath(fileNames[i], baseDir);
            var file = new FileInfo(resolvedPath);
            var loader = FindLoader(parameterTypes[i], file);
            result[i] = loader.Load(parameterTypes[i], file);
        }

        return result;
    }

    private static IZeFileLoader FindLoader(Type parameterType, FileInfo file)
    {
        foreach (var loader in Loaders)
        {
            if (loader.Match(parameterType, file))
            {
                return loader;
            }
        }

        return NullLoader;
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
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
