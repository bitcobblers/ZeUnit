# Custom Reporters & Delivering Reviewable Content

ZeUnit executes tests as an `IObservable<(ZeTest, Fact)>` stream (`ZeGlobal.Unit(builder)`). Every test result carries not only pass/fail status, but also duration, assertion messages, `MethodCodeInfo`, bound arguments, and `Fact.Actual` — making it straightforward to emit custom CI outputs or rich human-reviewable deliverables.

---

## 1. Built-in Reporters & Running a Reporting Harness

### Built-in Reporters

- `ConsoleReporter` (`ZeUnit.Reporters`) — writes each test's class/method, status, and assertions to `Console`.
- `TeamCityReporter` (`ZeUnit.Reporters`) — writes TeamCity service messages (`##teamcity[testStarted ...]`, etc.) to `TextWriter` (`Console.Out` by default).
- `CompoundReporter` (`ZeUnit.Reporters`) — fans out `OnNext`, `OnError`, and `OnCompleted` to a list of `IZeReporter`s (used automatically by `ZeBuilder.With(params IZeReporter[])`).
- `StoryReporter` (`ZeUnit.Story`) — compiles test groups into a Bootstrap HTML report (`story.html` by default).

### Wiring Reporters

`dotnet test` uses `VisualStudioZeUnitTestAdapter` (`IZeReporter` is not injected into `dotnet test` automatically). To run custom reporters, create a console entry point (like `ZeUnit.Demo/Program.cs`) or a dedicated verification/CI command:

```csharp
using System.Reactive.Linq;
using ZeUnit;
using ZeUnit.Reporters;
using ZeUnit.Story;

var builder = new ZeBuilder()
    .With(d => d.FromAssembly(typeof(Program).Assembly))
    .With(
        new ConsoleReporter(),
        new StoryReporter("artifacts/story.html"),
        new ReviewPackReporter("artifacts/review-pack.html"));

await ZeGlobal.Unit(builder).LastOrDefaultAsync();
```

*(Tip: use `.LastOrDefaultAsync()` rather than `.LastAsync()` if a filtered run could ever emit zero tests.)*

Because `ZeGlobal.Unit(builder)` returns `IObservable<(ZeTest, Fact)>`, you can also compose Rx operators directly on the stream before subscribing or awaiting.

---

## 2. Implementing a Custom `IZeReporter`

`IZeReporter` is `IObserver<(ZeTest, Fact)>` with three callbacks:

- `void OnNext((ZeTest, Fact) value)` — called as each `Fact` arrives (`ZeDependencyScheduler` synchronizes calls under a lock).
- `void OnError(Exception error)` — called on unhandled runner pipeline failure.
- `void OnCompleted()` — called when all waves finish; flush files/streams here.

### Available Data per `(ZeTest, Fact)` Event

| Source | Useful Members |
|---|---|
| `ZeTest` | `Name`, `Class`, `Method`, `Arguments` (`Func<object[]>?`), `DependsOn`, `Skipped`, `SkipReason`, `CodeInfo` (`FileName`, `LineNumber`, `Lifestyle`, `Requires`) |
| `Fact` | `State` (`Passed`, `Failed`, `Skipped`, `Deferred`, `Error`), `Duration`, `Actual` (`object?`), and `IEnumerable<ZeAssert>` (`Status`, `Message`, plus any custom `ZeAssert` subclass!) |

---

## 3. Customizing HTML Output with `ZeUnit.Story`

`ZeUnit.Story` renders Handlebars templates via `IDocumentPart` and `HandlebarsPart`:

```csharp
using ZeUnit.Story;

public sealed class CustomHeaderPart : HandlebarsPart
{
    public CustomHeaderPart()
    {
        this.Compile(new StringSource("<section class='card mb-3'><div class='card-header'><h3>{{name}}</h3></div>"));
    }
}
```

You can also subclass `CompileSource` to load `.hbs` templates from disk or embedded resources:

```csharp
public sealed class FileTemplateSource(string path) : CompileSource
{
    public override string Load() => File.ReadAllText(path);
}
```

---

## 4. Delivering Human-Reviewable Content to Validate Functionality

Automated assertions verify invariants (schema, totals, status codes), but many features still require **human review** to confirm quality, layout, tone, or visual correctness — for example:
- Rendered HTML emails, PDF/invoice layouts, SVG charts, or UI components
- LLM/prompt outputs, generated summaries, or copywriting
- Complex ETL/data-transformation diffs or golden-file migration comparisons
- Multi-step pricing schedules, quotes, or tax breakdowns

ZeUnit's functional return model (`Fact<TType>`) and extensible `ZeAssert` list let tests return **both** pass/fail assertions **and** structured review artifacts in one pass.

### Pattern 1: Attach Review Artifacts via `Fact<T>` and a Custom `ZeAssert`

Define a `ZeAssert` subclass carrying review metadata (`ZeStatus.Passed` so it never fails the test) and a helper extension on `Fact<T>`:

```csharp
using ZeUnit;

public sealed class ReviewArtifactAssert : ZeAssert
{
    public ReviewArtifactAssert(string title, string mediaType, string content, string? notes = null)
    {
        Status = ZeStatus.Passed;
        Title = title;
        MediaType = mediaType;
        Content = content;
        Notes = notes;
        Message = notes is null ? $"[Review] {title}" : $"[Review] {title}: {notes}";
    }

    public string Title { get; }
    public string MediaType { get; } // e.g., "text/html", "text/markdown", "application/json", "image/svg+xml"
    public string Content { get; }
    public string? Notes { get; }
}

public static class ReviewFactExtensions
{
    public static Fact<T> AttachForReview<T>(
        this Fact<T> fact,
        string title,
        string mediaType,
        Func<T, string> formatter,
        string? notes = null)
    {
        return (Fact<T>)fact.Assert(
            new ReviewArtifactAssert(title, mediaType, formatter(fact.Value), notes));
    }
}
```

A test validates all automated invariants **and** attaches the generated artifact for review:

```csharp
[LoadFiles("TestData/Invoices/")]
public Fact RendersCustomerInvoiceHtml(
    [ExtensionFilter(".invoice.json")] InvoiceData invoice)
{
    var html = new InvoiceRenderer().RenderHtml(invoice);

    return html
        .IsNotNull()
        .ContainsText(invoice.CustomerName)
        .ContainsText(invoice.InvoiceNumber)
        .AttachForReview(
            title: $"Invoice {invoice.InvoiceNumber}",
            mediaType: "text/html",
            formatter: rendered => rendered,
            notes: $"Verify alignment and tax line formatting for {invoice.CustomerName}.");
}
```

### Pattern 2: Build a Self-Contained Review Pack Reporter (`IZeReporter` + `HandlebarsPart`)

Collect `(ZeTest, Fact)` results, extract any `ReviewArtifactAssert` (or `fact.Actual` + `test.Arguments?.Invoke()` inputs), and render a reviewable HTML (or Markdown) report using `HandlebarsPart`:

```csharp
using System.Net;
using System.Text;
using ZeUnit;
using ZeUnit.Story;

public sealed class ReviewRowPart : HandlebarsPart
{
    public ReviewRowPart()
    {
        Compile(new StringSource("""
        <div class="card mb-4 border-{{badge}}">
          <div class="card-header d-flex justify-content-between">
            <strong>{{testName}}</strong>
            <span class="badge bg-{{badge}}">{{status}} ({{durationMs}} ms)</span>
          </div>
          <div class="card-body">
            {{#if notes}}<p class="text-muted">{{notes}}</p>{{/if}}
            {{#if isHtml}}
              <iframe sandbox="" style="width:100%;height:320px;border:1px solid #ddd" srcdoc="{{{escapedHtml}}}"></iframe>
            {{else}}
              <pre class="bg-light p-2 border rounded">{{content}}</pre>
            {{/if}}
          </div>
        </div>
        """));
    }
}

public sealed class ReviewPackReporter(string outputPath = "review-pack.html") : IZeReporter
{
    private readonly List<(ZeTest Test, Fact Fact)> _results = [];
    private readonly List<Exception> _errors = [];

    public void OnNext((ZeTest, Fact) value) => _results.Add(value);

    public void OnError(Exception error)
    {
        _errors.Add(error);
        OnCompleted();
    }

    public void OnCompleted()
    {
        var rowPart = new ReviewRowPart();
        var sb = new StringBuilder();
        sb.AppendLine("<!doctype html><html><head><meta charset='utf-8'><title>ZeUnit Review Pack</title>");
        sb.AppendLine("<link href='https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css' rel='stylesheet'></head>");
        sb.AppendLine("<body class='container py-4'><h1>Functionality Review Pack</h1>");

        foreach (var (test, fact) in _results)
        {
            var review = fact.OfType<ReviewArtifactAssert>().FirstOrDefault();
            var content = review?.Content ?? fact.Actual?.ToString() ?? string.Empty;
            var isHtml = string.Equals(review?.MediaType, "text/html", StringComparison.OrdinalIgnoreCase);

            sb.Append(rowPart.ToHtml(new
            {
                testName = test.Name,
                status = fact.State.ToString(),
                badge = fact.State == ZeStatus.Passed ? "success" : "danger",
                durationMs = Math.Round(fact.Duration.TotalMilliseconds, 1),
                notes = review?.Notes ?? string.Join("; ", fact.Select(a => a.Message)),
                isHtml,
                escapedHtml = WebUtility.HtmlEncode(content),
                content
            }));
        }

        sb.AppendLine("</body></html>");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        File.WriteAllText(outputPath, sb.ToString());
    }
}
```

### Best Practices for Reviewable Test Reports

1. **Combine automated assertions with human review**: Never rely solely on visual review — assert structural invariants (non-empty, required tokens, totals, valid XML/JSON) before `.AttachForReview(...)` so regressions fail CI automatically.
2. **Sandbox embedded HTML**: Render untrusted or generated HTML inside `<iframe sandbox="" srcdoc="...">` (with attribute-encoded content) rather than injecting raw HTML directly into the report page.
3. **Include inputs alongside outputs**: When using `[LoadFile]` / `[LoadFileGroups]` / `[InlineData]`, render both the scenario key (`test.Name`) and key inputs (or `fact.Actual` vs expected) so reviewers have full context without opening the repo.
4. **Emit CI artifacts**: Write review packs into an untracked artifact folder (e.g., `TestResults/review-pack.html` or `review-pack.md`) so PR reviewers can download and inspect them without dirtying Git.
