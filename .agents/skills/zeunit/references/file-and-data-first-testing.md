# File & Data-First Testing with Binders

ZeUnit encourages **file- and data-first testing**: instead of hardcoding dozens of `[InlineData]` cases or writing Gherkin/SpecFlow step glue, store domain payloads, specs, and golden outputs as files in a directory and bind them directly to typed test method parameters. Adding a new test case becomes dropping a file (or input/expected file pair) into a folder.

---

## 1. Built-in Method Binders (`ZeUnit.Binders`)

| Attribute | Target | Behavior |
|---|---|---|
| `[InlineData(params object[] args)]` | Method (`AllowMultiple = true`) | Passes literal argument arrays directly to the method. |
| `[LoadFile(params string[] fileNames)]` | Method (`AllowMultiple = true`) | Binds each listed file to the corresponding method parameter by position, using deferred loading. Stack `[LoadFile]` for multiple scenarios. |
| `[LoadFiles(string directory)]` | Method (`AllowMultiple = true`) | Emits one test invocation per matching file in `directory`. Test method must take **exactly 1 parameter** (optionally decorated with `[ExtensionFilter(".ext")]`). |
| `[LoadFileGroups(string directory)]` | Method (`AllowMultiple = true`) | Pairs multiple files sharing a common group prefix across **all** parameters, where every parameter has `[ExtensionFilter(".ext")]`. Incomplete groups are skipped. |

---

## 2. How `IZeFileLoader` Resolves Parameter Types

`LoadFileMethodComposer` (used by `[LoadFile]`, `[LoadFiles]`, and `[LoadFileGroups]`) matches each parameter type and file extension in **strict precedence order**:

| Priority | Parameter Type / Condition | Loader | Notes |
|---|---|---|---|
| 1 | `System.IO.Stream` | `StreamFileLoader` | Opens `file.OpenRead()`. Caller should dispose it. |
| 2 | `System.IO.FileStream` | `FileStreamFileLoader` | Opens `file.OpenRead()`. Caller should dispose it. |
| 3 | `byte[]` | `ByteArrayFileLoader` | Reads full byte array (beware UTF-8 BOM `EF BB BF` if comparing ASCII). |
| 4 | `string` | `StringFileLoader` | Reads full text via `file.OpenText().ReadToEnd()`. |
| 5 | `System.Xml.Linq.XDocument` | `XDocumentFileLoader` | Parses XML via `XDocument.Load`. |
| 6 | `System.Text.Json.Nodes.JsonObject` | `JsonObjectFileLoader` | Parses JSON via `JsonNode.Parse`. |
| 7 | File extension `.xml` (case-insensitive) | `DeserializeXmlLoad` | Deserializes into the parameter's POCO type via `XmlSerializer`. |
| 8 | File extension `.json` (case-insensitive) | `DeserializeJsonLoad` | Deserializes into the parameter's POCO type via `JsonSerializer.Deserialize(text, type, new JsonSerializerOptions())`. |
| 9 | Fallback | `NullFileLoader` | Returns `null`. |

> **JSON casing note:** `DeserializeJsonLoad` uses default `JsonSerializerOptions` (case-sensitive property matching). Match JSON keys to your POCO property names (or `[JsonPropertyName("...")]`), or write a custom `IZeMethodBinder` / `IZeFileLoader` if you need `PropertyNameCaseInsensitive = true`.

---

## 3. File-First Patterns in Practice

### Pattern A: Single-File Directory Suite (`[LoadFiles]`)

Drop any `.invoice.json` files into `TestData/Invoices/` and every file automatically becomes a separate test case:

```csharp
public class InvoiceSchemaTests
{
    [LoadFiles("TestData/Invoices/")]
    public Fact InvoiceTotalsMatchLineItems(
        [ExtensionFilter(".invoice.json")] InvoiceDto invoice)
    {
        var lineSum = invoice.Lines.Sum(l => l.Quantity * l.UnitPrice);
        return invoice.Total.Is(lineSum);
    }
}
```

### Pattern B: Input / Expected Golden-Pair Suite (`[LoadFileGroups]`)

Name paired files with a shared prefix (`case-001.input.json` + `case-001.expected.json`, `case-002.input.json` + `case-002.expected.json`):

```csharp
[LamarContainer(typeof(PricingRegistry))]
public class PricingGoldenFileTests(IPricingEngine engine)
{
    [LoadFileGroups("TestData/PricingCases/")]
    public Fact EngineMatchesGoldenOutput(
        [ExtensionFilter(".input.json")] PricingRequest request,
        [ExtensionFilter(".expected.json")] PricingQuote expected)
    {
        var actual = engine.Quote(request);
        return actual.Total.Is(expected.Total)
            .IsGreaterThanOrEqualTo(0m);
    }
}
```

How `LoadFileGroupsFromDirectoryFileMapper` pairs files:
- `DirectoryExtensionFileMapFromBinding` checks if `file.Name.EndsWith(ext)` for any parameter's `[ExtensionFilter]`.
- `GroupName` is computed as `file.Name.Replace(matchedExtension, string.Empty)` (so `case-001.input.json` and `case-001.expected.json` both get `GroupName = "case-001"`).
- Note: `PhysicalFileProvider.GetDirectoryContents(string.Empty)` enumerates the **top level** of `directory` (non-recursive), and every parameter must have a non-empty `[ExtensionFilter]`.

### `.csproj` Setup Checklist

Ensure test data files are copied to the build output directory, because relative paths resolve from `Environment.CurrentDirectory` (which VSTest and standalone runners set to the test assembly output folder):

```xml
<ItemGroup>
  <None Update="TestData\**\*">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

---

## 4. Building Custom Data-First & File-First Binders

When built-in `[LoadFiles]` / `[LoadFileGroups]` rules are not flexible enough (e.g., recursive subdirectories, CSV tables, JSON-array scenario files, YAML, or optional expected files), build a custom mapper or binder:

### Option 1: Custom `ILoadDirectoryMethodFileMapper`

Reuse `LoadDirectoryMethodComposer<TMapper>` and `IZeFileLoader` automatically by implementing `ILoadDirectoryMethodFileMapper`:

```csharp
using Microsoft.Extensions.FileProviders;
using ZeUnit.Binders;

public sealed class RecursiveJsonMapper : ILoadDirectoryMethodFileMapper
{
    public IEnumerable<string[]> Bind(IDirectoryContents files, string[] extensions)
    {
        var ext = extensions.FirstOrDefault() ?? ".json";
        foreach (var entry in files)
        {
            if (entry.IsDirectory && entry.PhysicalPath is not null)
            {
                foreach (var nested in Directory.EnumerateFiles(entry.PhysicalPath, $"*{ext}", SearchOption.AllDirectories))
                {
                    yield return [nested];
                }
            }
            else if (!entry.IsDirectory && entry.Name.EndsWith(ext, StringComparison.OrdinalIgnoreCase) && entry.PhysicalPath is not null)
            {
                yield return [entry.PhysicalPath];
            }
        }
    }
}

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class LoadRecursiveFilesAttribute(string directory)
    : ZeBinderAttribute<LoadDirectoryMethodComposer<RecursiveJsonMapper>>, ILoadFilesAttribute
{
    public string Directory { get; } = directory;
}
```

### Option 2: Custom Structured-Data Binder (CSV / JSONL / Domain Spec Table)

Emit descriptive `MethodBinderInfo.Key` values (e.g., scenario ID or row number) and defer parsing/deserialization inside `() => ...`:

```csharp
using System.Reflection;
using System.Text.Json;
using ZeUnit;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class JsonLinesCasesAttribute(string relativePath)
    : ZeBinderAttribute<JsonLinesCasesBinder>
{
    public string RelativePath { get; } = relativePath;
}

public sealed class JsonLinesCasesBinder(ZeBinderAttribute attribute) : IZeMethodBinder
{
    private readonly JsonLinesCasesAttribute _attr = (JsonLinesCasesAttribute)attribute;

    public IEnumerable<MethodBinderInfo> Get(MethodInfo method)
    {
        var paramTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();
        var fullPath = Path.GetFullPath(_attr.RelativePath, Environment.CurrentDirectory);
        var lines = File.ReadAllLines(fullPath);

        for (var i = 0; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var line = lines[i];
            var rowKey = $"{Path.GetFileName(fullPath)}#L{i + 1}";

            yield return new MethodBinderInfo(rowKey, () =>
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                // Map either 1 DTO parameter or multi-parameter JSON array/properties
                if (paramTypes.Length == 1)
                {
                    return [JsonSerializer.Deserialize(line, paramTypes[0])!];
                }
                return paramTypes.Select((t, idx) =>
                    JsonSerializer.Deserialize(root[idx].GetRawText(), t)!).ToArray();
            });
        }
    }

    public void Dispose() { }
}
```
