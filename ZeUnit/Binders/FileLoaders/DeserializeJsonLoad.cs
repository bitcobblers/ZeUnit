// See https://aka.ms/new-console-template for more information

namespace ZeUnit.Binders.FileLoaders;

using System.Text.Json;

public class DeserializeJsonLoad : IZeFileLoader
{
    public bool Match(Type type, FileInfo file) => file.Extension.ToLower() == ".json";

    public object Load(Type type, FileInfo file)
    {
        using var reader = file.OpenText();
        var text = reader.ReadToEnd();
        return JsonSerializer.Deserialize(text, type, new JsonSerializerOptions())!;
    }
}
