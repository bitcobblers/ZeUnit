using System.Xml.Linq;
using ZeUnit.Assertions;
using ZeUnit.Binders.FileLoaders;

namespace ZeUnit.Tests;

public class XDocumentFileLoaderTests
{
    public Fact LoadsXmlContentIntoXDocumentWithoutUriError()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"zeunit-xdocument-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(tempFile, "<root><item id=\"1\">ok</item></root>");
            var loader = new XDocumentFileLoader();
            var doc = (XDocument)loader.Load(typeof(XDocument), new FileInfo(tempFile));

            return new Fact<string?>(doc.Root?.Element("item")?.Value).Is("ok");
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}
