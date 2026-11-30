// See https://aka.ms/new-console-template for more information

namespace ZeUnit.Binders.FileLoaders;
public class StringFileLoader : ZeTypeFileLoader<string>
{
    public override object Load(Type type, FileInfo file)
    {
        using var reader = file.OpenText();
        return reader.ReadToEnd();
    }
}
