---
name: zeunit
description: >-
  Write, structure, and extend .NET tests using ZeUnit. Use when authoring new
  ZeUnit test suites, using Fact/Task<Fact>/IEnumerable<Fact>/IObservable<Fact>
  assertions, wiring DI or mocks with class composers (Lamar, Autofac,
  FakeItEasy, [Only], or custom IZeClassComposer), implementing file/data-first
  tests with built-in or custom method binders ([LoadFile], [LoadFiles],
  [LoadFileGroups], IZeMethodBinder), configuring test lifecycles and
  dependencies (ReEntrySuite, [DependsOn]), or building custom IZeReporter /
  ZeUnit.Story reports to deliver reviewable output to users.
---

# ZeUnit Test Authoring & Extension Guide

ZeUnit is a functional-first, reactive (`System.Reactive`) .NET testing framework built to bridge unit testing and fixture/data-driven integration testing without external wiki/Gherkin interpreters.

## Core Rules for Writing ZeUnit Tests

1. **No test-method attribute required**: Every `public` instance method on a `public` class (outside namespace `ZeUnit`) whose return type is one of the 4 runner types is discovered as a test:
   - `Fact` (one result, synchronous)
   - `Task<Fact>` (one result, asynchronous)
   - `IEnumerable<Fact>` (many results, synchronous — ideal for `yield return` multi-assertions)
   - `IObservable<Fact>` (many results, reactive/asynchronous)
2. **Return every assertion (`Fact` does not throw)**: Assertions return `Fact` / `Fact<TType>`. Never write a standalone `actual.Is(expected);` statement without returning or `yield return`ing it — discarded `Fact` values are never reported.
3. **Transient by default, concurrent within waves**: Each test invocation gets a new class instance (`TransientLifecycleFactory`), and independent tests in the same topological wave run concurrently (`ZeDependencyScheduler`). Inherit `ReEntrySuite` when methods in a class intentionally share instance state, and use `[DependsOn(...)]` when ordering matters.
4. **Compose dependencies on constructors, data on methods**:
   - **Class Composers** (`ZeComposerAttribute<TComposer>`) populate constructor parameters (DI containers, mocks, shared singletons, config/environments).
   - **Method Binders** (`ZeBinderAttribute<TBinder>`) expand a test method into zero or more parameterized invocations (`[InlineData]`, `[LoadFile]`, `[LoadFiles]`, `[LoadFileGroups]`, or custom binders).

## Minimal Project & Test Example

A VSTest-runnable ZeUnit test project references `Microsoft.NET.Test.Sdk`, `ZeUnit`, and `ZeUnit.TestAdapter` (plus optional `ZeUnit.Lamar`, `ZeUnit.Autofac`, `ZeUnit.FakeItEasy`, `ZeUnit.Story`):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="ZeUnit" />
    <PackageReference Include="ZeUnit.TestAdapter" />
  </ItemGroup>
</Project>
```

```csharp
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Binders;

namespace MyApp.Tests;

public class PricingTests
{
    public Fact DefaultDiscountIsZero() =>
        new PriceCalculator().Discount.Is(0m);

    [InlineData(100, 10, 90)]
    [InlineData(200, 25, 150)]
    public Fact AppliesPercentageDiscount(decimal price, decimal pct, decimal expected) =>
        new PriceCalculator().ApplyDiscount(price, pct).Is(expected);

    public IEnumerable<Fact> RejectsInvalidDiscount()
    {
        var calc = new PriceCalculator();
        yield return calc.IsNotNull();
        yield return Is<ArgumentOutOfRangeException>.Thrown(() => calc.ApplyDiscount(100m, -5m));
    }

    public async Task<Fact> LoadsQuoteAsync()
    {
        var quote = await new QuoteClient().GetQuoteAsync("SKU-1");
        return quote.Total.IsGreaterThan(0m);
    }
}
```

## Reference Guides (Load as Needed)

Choose the reference file matching the task:

| Topic | Reference | When to Read |
|---|---|---|
| Assertions, Return Types, Lifecycles & Dependencies | [assertions-and-lifecycles.md](./references/assertions-and-lifecycles.md) | Choosing assertion extensions, multi-assertions, exception checks, skipping, `ReEntrySuite`, `[DependsOn]`, or custom lifecycles. |
| Class Composers, Method Binders & DI | [composers-and-di.md](./references/composers-and-di.md) | Using `[LamarContainer]`, `[AutofacModule]`, `[Fakes]`, `FakeAttribute`, `[Only]`, partial DI composition, or writing custom class composers / method binders. |
| File & Data-First Testing | [file-and-data-first-testing.md](./references/file-and-data-first-testing.md) | Designing data/file-driven integration tests with `[LoadFile]`, `[LoadFiles]`, `[LoadFileGroups]`, `IZeFileLoader`, or custom directory/file binders. |
| Custom Reporters & Reviewable Output | [custom-reporting-and-reviewables.md](./references/custom-reporting-and-reviewables.md) | Implementing `IZeReporter`, customizing `ZeUnit.Story` HTML templates, or producing human-reviewable reports/artifacts to validate behavior. |

## Verification Commands

1. **Build**:
   ```bash
   dotnet build
   ```
   *(In sandboxed environments where `GitVersion.MSBuild` fails on named mutexes, add `-p:DisableGitVersionTask=true`.)*
2. **Run via VSTest (`dotnet test`)**:
   ```bash
   dotnet test --no-build
   ```
   Verify expected total, passed, and skipped counts with `0` failed.
3. **Run standalone runner with custom `IZeReporter`s** (for custom console/HTML/review-pack reports):
   ```csharp
   var builder = new ZeBuilder()
       .With(d => d.FromAssembly(typeof(Program).Assembly))
       .With(new ConsoleReporter(), new StoryReporter("story.html"));

   await ZeGlobal.Unit(builder).LastAsync();
   ```
   *(Note: running `ZeUnit.Demo` as an executable overwrites `ZeUnit.Demo/story.html`.)*
