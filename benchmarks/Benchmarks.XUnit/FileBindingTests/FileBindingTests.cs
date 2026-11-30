using System.Text;
using System.Text.Json;
using System.Xml.Serialization;
using Benchmarks.Shared;
using Xunit;

namespace Benchmarks.XUnit.FileBindingTests;

public class SingleFileBindingTests
{
    private static void AssertFileStreamText()
    {
        using var stream = File.OpenRead(FileTestDataHelper.ResolvePath("FileTests/test.txt"));
        using var reader = new StreamReader(stream);
        Assert.Equal("test", reader.ReadToEnd());
    }

    private static void AssertFileString() =>
        Assert.Equal("test", File.ReadAllText(FileTestDataHelper.ResolvePath("FileTests/test.txt")));

    private static void AssertFileBytes()
    {
        var bytes = File.ReadAllBytes(FileTestDataHelper.ResolvePath("FileTests/test.txt"));
        Assert.True(Encoding.ASCII.GetBytes("test").SequenceEqual(bytes.Skip(3)));
    }

    private static void AssertXmlPoco()
    {
        using var stream = File.OpenRead(FileTestDataHelper.ResolvePath("FileTests/test.xml"));
        var actual = (SomePocoType)new XmlSerializer(typeof(SomePocoType)).Deserialize(stream)!;
        Assert.Equal("test", actual.Text);
    }

    private static void AssertJsonPoco()
    {
        using var stream = File.OpenRead(FileTestDataHelper.ResolvePath("FileTests/test.json"));
        var actual = JsonSerializer.Deserialize<SomePocoType>(stream)!;
        Assert.Equal("test", actual.Text);
    }

    [Fact] public void LoadFileStream1() => AssertFileStreamText();
    [Fact] public void LoadFileStream2() => AssertFileStreamText();
    [Fact] public void LoadFileStream3() => AssertFileStreamText();
    [Fact] public void LoadFileStream4() => AssertFileStreamText();

    [Fact] public void LoadFileText1() => AssertFileString();
    [Fact] public void LoadFileText2() => AssertFileString();
    [Fact] public void LoadFileText3() => AssertFileString();
    [Fact] public void LoadFileText4() => AssertFileString();

    [Fact] public void LoadFileBytes1() => AssertFileBytes();
    [Fact] public void LoadFileBytes2() => AssertFileBytes();
    [Fact] public void LoadFileBytes3() => AssertFileBytes();
    [Fact] public void LoadFileBytes4() => AssertFileBytes();

    [Fact] public void LoadXml1() => AssertXmlPoco();
    [Fact] public void LoadXml2() => AssertXmlPoco();

    [Fact] public void LoadJson1() => AssertJsonPoco();
    [Fact] public void LoadJson2() => AssertJsonPoco();
}

public class DirectoryFileBindingTests
{
    public static IEnumerable<object[]> AllDirectoryFiles() =>
        FileTestDataHelper.GetFiles("FileTests/test/").Select(f => new object[] { Path.GetFileName(f), File.ReadAllText(f) });

    public static IEnumerable<object[]> SampleDirectoryFiles() =>
        FileTestDataHelper.GetFiles("FileTests/test/", ".sample.txt").Select(f => new object[] { Path.GetFileName(f), File.ReadAllText(f) });

    public static IEnumerable<object[]> FilePairs() =>
        FileTestDataHelper.GetFilePairs("FileTests/test/").Select(p => new object[] { Path.GetFileName(p.TestFile), File.ReadAllText(p.TestFile), File.ReadAllText(p.ResultFile) });

    [Theory]
    [MemberData(nameof(AllDirectoryFiles))]
    public void LoadedAllFilesFromDirectory(string fileName, string fileString)
    {
        Assert.NotEmpty(fileName);
        Assert.NotEmpty(fileString);
    }

    [Theory]
    [MemberData(nameof(SampleDirectoryFiles))]
    public void LoadedSampleFilesFromDirectory(string fileName, string fileString)
    {
        Assert.NotEmpty(fileName);
        Assert.NotEmpty(fileString);
    }

    [Theory]
    [MemberData(nameof(FilePairs))]
    public void LoadedFilePairsFromDirectory(string pairName, string test, string result)
    {
        Assert.NotEmpty(pairName);
        Assert.Equal(result, test);
    }
}
