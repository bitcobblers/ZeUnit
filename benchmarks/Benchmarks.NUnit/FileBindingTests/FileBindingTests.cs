using System.Text;
using System.Text.Json;
using System.Xml.Serialization;
using Benchmarks.Shared;
using NUnit.Framework;

namespace Benchmarks.NUnit.FileBindingTests;

public class SingleFileBindingTests
{
    private static void AssertFileStreamText()
    {
        using var stream = File.OpenRead(FileTestDataHelper.ResolvePath("FileTests/test.txt"));
        using var reader = new StreamReader(stream);
        Assert.That(reader.ReadToEnd(), Is.EqualTo("test"));
    }

    private static void AssertFileString() =>
        Assert.That(File.ReadAllText(FileTestDataHelper.ResolvePath("FileTests/test.txt")), Is.EqualTo("test"));

    private static void AssertFileBytes()
    {
        var bytes = File.ReadAllBytes(FileTestDataHelper.ResolvePath("FileTests/test.txt"));
        Assert.That(Encoding.ASCII.GetBytes("test").SequenceEqual(bytes.Skip(3)), Is.True);
    }

    private static void AssertXmlPoco()
    {
        using var stream = File.OpenRead(FileTestDataHelper.ResolvePath("FileTests/test.xml"));
        var actual = (SomePocoType)new XmlSerializer(typeof(SomePocoType)).Deserialize(stream)!;
        Assert.That(actual.Text, Is.EqualTo("test"));
    }

    private static void AssertJsonPoco()
    {
        using var stream = File.OpenRead(FileTestDataHelper.ResolvePath("FileTests/test.json"));
        var actual = JsonSerializer.Deserialize<SomePocoType>(stream)!;
        Assert.That(actual.Text, Is.EqualTo("test"));
    }

    [Test] public void LoadFileStream1() => AssertFileStreamText();
    [Test] public void LoadFileStream2() => AssertFileStreamText();
    [Test] public void LoadFileStream3() => AssertFileStreamText();
    [Test] public void LoadFileStream4() => AssertFileStreamText();

    [Test] public void LoadFileText1() => AssertFileString();
    [Test] public void LoadFileText2() => AssertFileString();
    [Test] public void LoadFileText3() => AssertFileString();
    [Test] public void LoadFileText4() => AssertFileString();

    [Test] public void LoadFileBytes1() => AssertFileBytes();
    [Test] public void LoadFileBytes2() => AssertFileBytes();
    [Test] public void LoadFileBytes3() => AssertFileBytes();
    [Test] public void LoadFileBytes4() => AssertFileBytes();

    [Test] public void LoadXml1() => AssertXmlPoco();
    [Test] public void LoadXml2() => AssertXmlPoco();

    [Test] public void LoadJson1() => AssertJsonPoco();
    [Test] public void LoadJson2() => AssertJsonPoco();
}

public class DirectoryFileBindingTests
{
    public static IEnumerable<string> AllDirectoryFiles() =>
        FileTestDataHelper.GetFiles("FileTests/test/").Select(File.ReadAllText);

    public static IEnumerable<string> SampleDirectoryFiles() =>
        FileTestDataHelper.GetFiles("FileTests/test/", ".sample.txt").Select(File.ReadAllText);

    public static IEnumerable<TestCaseData> FilePairs() =>
        FileTestDataHelper.GetFilePairs("FileTests/test/").Select(p => new TestCaseData(File.ReadAllText(p.TestFile), File.ReadAllText(p.ResultFile)));

    [TestCaseSource(nameof(AllDirectoryFiles))]
    public void LoadedAllFilesFromDirectory(string fileString) => Assert.That(fileString, Is.Not.Empty);

    [TestCaseSource(nameof(SampleDirectoryFiles))]
    public void LoadedSampleFilesFromDirectory(string fileString) => Assert.That(fileString, Is.Not.Empty);

    [TestCaseSource(nameof(FilePairs))]
    public void LoadedFilePairsFromDirectory(string test, string result) => Assert.That(test, Is.EqualTo(result));
}
