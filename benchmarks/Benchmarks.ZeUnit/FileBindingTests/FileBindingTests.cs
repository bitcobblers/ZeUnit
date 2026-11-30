using System.Text;
using Benchmarks.Shared;
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Binders;

namespace Benchmarks.ZeUnit.FileBindingTests;

public class SingleFileBindingTests
{
    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileStream1(FileStream stream) { using var r = new StreamReader(stream); return r.ReadToEnd().Is("test"); }

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileStream2(FileStream stream) { using var r = new StreamReader(stream); return r.ReadToEnd().Is("test"); }

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileStream3(FileStream stream) { using var r = new StreamReader(stream); return r.ReadToEnd().Is("test"); }

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileStream4(FileStream stream) { using var r = new StreamReader(stream); return r.ReadToEnd().Is("test"); }

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileText1(string actual) => actual.Is("test");

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileText2(string actual) => actual.Is("test");

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileText3(string actual) => actual.Is("test");

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileText4(string actual) => actual.Is("test");

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileBytes1(byte[] actual) => Encoding.ASCII.GetBytes("test").SequenceEqual(actual.Skip(3)).True();

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileBytes2(byte[] actual) => Encoding.ASCII.GetBytes("test").SequenceEqual(actual.Skip(3)).True();

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileBytes3(byte[] actual) => Encoding.ASCII.GetBytes("test").SequenceEqual(actual.Skip(3)).True();

    [LoadFile("FileTests/test.txt")]
    public Fact LoadFileBytes4(byte[] actual) => Encoding.ASCII.GetBytes("test").SequenceEqual(actual.Skip(3)).True();

    [LoadFile("FileTests/test.xml")]
    public Fact LoadXml1(SomePocoType actual) => actual.Text.Is("test");

    [LoadFile("FileTests/test.xml")]
    public Fact LoadXml2(SomePocoType actual) => actual.Text.Is("test");

    [LoadFile("FileTests/test.json")]
    public Fact LoadJson1(SomePocoType actual) => actual.Text.Is("test");

    [LoadFile("FileTests/test.json")]
    public Fact LoadJson2(SomePocoType actual) => actual.Text.Is("test");
}

public class DirectoryFileBindingTests
{
    [LoadFiles("FileTests/test/")]
    public Fact LoadedAllFilesFromDirectory(string fileString) => fileString.IsNotEmpty();

    [LoadFiles("FileTests/test/")]
    public Fact LoadedSampleFilesFromDirectory([ExtensionFilter(".sample.txt")] string fileString) => fileString.IsNotEmpty();

    [LoadFileGroups("FileTests/test/")]
    public Fact LoadedFilePairsFromDirectory(
        [ExtensionFilter(".test.txt")] string test,
        [ExtensionFilter(".result.txt")] string result) => test.Is(result);
}
