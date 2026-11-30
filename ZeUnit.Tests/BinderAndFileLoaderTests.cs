using System.Reflection;
using System.Text.Json.Nodes;
using ZeUnit.Assertions;
using ZeUnit.Binders;
using ZeUnit.Binders.FileLoaders;

namespace ZeUnit.Tests;

public class BinderAndFileLoaderTests
{
    private sealed class SamplePayload
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class DummyMethodHost
    {
        internal void Consume(string text) { }
    }

    public Fact LoadFileMethodComposerUsesActualFileNameAsKey()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"zeunit-key-{Guid.NewGuid():N}.txt");
        File.WriteAllText(tempFile, "hello");
        try
        {
            var method = typeof(DummyMethodHost).GetMethod(
                nameof(DummyMethodHost.Consume),
                BindingFlags.Instance | BindingFlags.NonPublic)!;

            using var composer = new LoadFileMethodComposer(new LoadFileAttribute(tempFile));
            var info = composer.Get(method).Single();

            return (info.Key == Path.GetFileName(tempFile) && Equals(info.Arguments[0], "hello"),
                $"Expected key '{Path.GetFileName(tempFile)}', got '{info.Key}'");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    public Fact FileLoadersReadContentAndReleaseFileHandles()
    {
        var txtPath = Path.Combine(Path.GetTempPath(), $"zeunit-str-{Guid.NewGuid():N}.txt");
        var jsonPath = Path.Combine(Path.GetTempPath(), $"zeunit-json-{Guid.NewGuid():N}.json");
        File.WriteAllText(txtPath, "zeunit-text");
        File.WriteAllText(jsonPath, "{\"Name\":\"zeunit\"}");

        try
        {
            var str = (string)new StringFileLoader().Load(typeof(string), new FileInfo(txtPath));
            var jObj = (JsonObject)new JsonObjectFileLoader().Load(typeof(JsonObject), new FileInfo(jsonPath));
            var poco = (SamplePayload)new DeserializeJsonLoad().Load(typeof(SamplePayload), new FileInfo(jsonPath));

            File.Delete(txtPath);
            File.Delete(jsonPath);

            var deleted = !File.Exists(txtPath) && !File.Exists(jsonPath);
            return (deleted && str == "zeunit-text" && jObj["Name"]?.GetValue<string>() == "zeunit" && poco.Name == "zeunit",
                $"deleted={deleted}, str={str}, poco={poco.Name}");
        }
        finally
        {
            if (File.Exists(txtPath)) File.Delete(txtPath);
            if (File.Exists(jsonPath)) File.Delete(jsonPath);
        }
    }
}
