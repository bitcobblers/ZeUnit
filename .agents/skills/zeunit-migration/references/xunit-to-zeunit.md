# xUnit (v2 & v3 / 4.x) to ZeUnit Conversion Guide

This guide covers migrating both **xUnit v2 (`2.x`)** and **xUnit v3 (`3.x` / `4.x`)** test projects to ZeUnit.

---

## 1. Project & Package Migration (`.csproj`)

| xUnit v2 / v3 | ZeUnit Equivalent |
|---|---|
| `xunit` (`2.x`) or `xunit.v3` (`3.x`/`4.x`) | `ZeUnit` |
| `xunit.runner.visualstudio` | `ZeUnit.TestAdapter` |
| `Microsoft.NET.Test.Sdk` *(optional in pure MTP xUnit v3)* | `Microsoft.NET.Test.Sdk` *(required for VSTest / `dotnet test`)* |
| `<OutputType>Exe</OutputType>` *(xUnit v3)* | Remove (default library output for test projects) |
| `<IsTestingPlatformApplication>` / `<UseMicrosoftTestingPlatformRunner>` *(xUnit v3)* | Remove |
| Manual `Lamar` / `Autofac` / `FakeItEasy` fixture glue | Optional `ZeUnit.Lamar`, `ZeUnit.Autofac`, `ZeUnit.FakeItEasy`, `ZeUnit.Story` |

**Target `.csproj`:**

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

---

## 2. Attributes, Signatures & Discovery

| xUnit (v2 & v3) | ZeUnit | Notes |
|---|---|---|
| `[Fact] public void Foo()` | `public Fact Foo()` | Drop `[Fact]`; return `Fact`. |
| `[Fact] public async Task FooAsync()` | `public async Task<Fact> FooAsync()` | Drop `[Fact]`; return `Task<Fact>`. |
| `[Theory] [InlineData(...)] public void Foo(int a)` | `[InlineData(...)] public Fact Foo(int a)` | Drop `[Theory]`; `[InlineData]` is in `ZeUnit.Binders`. |
| `[Fact(Skip = "reason")]` | `[Skip("reason")] public Fact Foo()` | `[Skip]` works on methods or classes (`ZeUnit`). |
| `Assert.Skip("reason")` *(xUnit v3)* | `return Is.Skipped("reason");` | Runtime skip (`ZeUnit.Assertions`). |
| `Assert.SkipWhen(cond, "msg")` / `SkipUnless` *(v3)* | `if (cond) return Is.Skipped("msg");` | Conditional early return. |
| `[assembly: CollectionBehavior(...)]` (v2) / `[assembly: Parallelization(...)]` (v3 4.x) | Remove | ZeUnit schedules topological waves concurrently via `ZeDependencyScheduler`; isolate ordered tests with `[DependsOn]` / `ReEntrySuite`. |

---

## 3. Complete `Xunit.Assert` $\rightarrow$ `ZeUnit.Assertions` Mapping

| xUnit Assertion | ZeUnit Equivalent | Notes |
|---|---|---|
| `Assert.Equal(expected, actual)` | `actual.Is(expected)` | **Argument order flips**: `actual` is the receiver (`actual.Is(expected)`). |
| `Assert.NotEqual(unexpected, actual)` | `actual.IsNot(unexpected)` | Argument order flips. |
| `Assert.True(cond)` / `Assert.True(cond, msg)` | `cond.True(msg)` or `return cond;` or `(cond, msg)` | Implicit `bool` and `(bool, string)` supported. |
| `Assert.False(cond)` / `Assert.False(cond, msg)` | `cond.False(msg)` | Custom failure message optional. |
| `Assert.Null(obj)` | `obj.IsNull()` | Works on reference/nullable values and `Fact`. |
| `Assert.NotNull(obj)` | `obj.IsNotNull()` | Chainable: `obj.IsNotNull().Is("val")`. |
| `var x = Assert.IsType<T>(obj);` | `obj.IsType<T>()` | Returns `Fact<T>` so subsequent chained `.Is(...)` calls see `T`. |
| `Assert.IsAssignableFrom<T>(obj)` | `(obj is T).True()` or `obj.IsType<T>()` | `IsType<T>` checks `actual is TExpected` in ZeUnit. |
| `Assert.InRange(val, low, high)` | `val.IsBetween(low, high)` | Inclusive bounds. |
| `Assert.StartsWith(prefix, actual)` | `actual.StartsWithText(prefix)` | Receiver is `actual`, default `StringComparison.Ordinal`. |
| `Assert.EndsWith(suffix, actual)` | `actual.EndsWithText(suffix)` | Receiver is `actual`. |
| `Assert.Contains(substr, actual, cmp)` | `actual.ContainsText(substr, cmp)` | Receiver is `actual`. |
| `Assert.Matches(pattern, actual)` | `actual.MatchesRegex(pattern)` | Receiver is `actual`. |
| `Assert.Empty(seq)` / `Assert.NotEmpty(seq)` | `seq.IsEmpty()` / `seq.IsNotEmpty()` | Works on `IEnumerable<T>` and strings (`IsEmptyOrNull`). |
| `Assert.Contains(item, seq)` | `seq.HasItem(item)` | Receiver is `seq`. |
| `Assert.Single(seq)` | `seq.HasCount(1)` | Or chain `seq.HasCount(1)` with item check. |
| `Assert.Equal(expectedSeq, actualSeq)` | `actualSeq.SequenceIs(expectedSeq)` | Enumerable element-by-element equality. |
| `Assert.Throws<TEx>(() => Act())` | `Is<TEx>.Thrown(() => Act())` | Also supports `Is<TEx>.Thrown(fn, arg1..arg4)`. |
| `await Assert.ThrowsAsync<TEx>(async () => ...)` | `await Is<TEx>.ThrownAsync(async () => ...)` | Returns `Task<Fact>`. |
| `Assert.Multiple(() => ...)` | `public IEnumerable<Fact> ... { yield return ...; }` | Yield one `Fact` per assertion. |
| `Assert.Fail("msg")` | `return (false, "msg");` | Emits failed `Fact` with message. |

---

## 4. Data Sources, Fixtures, Lifecycles & Output

### Data-Driven Tests (`[MemberData]` / `[ClassData]` / `TheoryData`)

- **Static literals**: `[InlineData(...)]` converts 1:1 (`using ZeUnit.Binders;`).
- **File-backed `[MemberData]`** (e.g., reading `Directory.GetFiles(...)` or `File.ReadAllText(...)`): replace directly with `[LoadFile]`, `[LoadFiles]`, or `[LoadFileGroups]` — see [File & Data-First Testing](../../zeunit/references/file-and-data-first-testing.md).
- **In-memory `[MemberData]` / `[ClassData]`**: implement a small custom `IZeMethodBinder` + `ZeBinderAttribute<TBinder>` (or convert small finite sets to stacked `[InlineData]` or `IEnumerable<Fact>` loops if single-case grouping is acceptable).

### Fixtures & Lifecycles

| xUnit Pattern | ZeUnit Equivalent |
|---|---|
| Class constructor + `IDisposable` | Class constructor + `IDisposable` *(exact 1:1 match — ZeUnit uses `TransientLifecycleFactory` by default)*. |
| `IAsyncLifetime.InitializeAsync` / `DisposeAsync` | Synchronous constructor setup where possible, or lazy `Task` initialization in class / custom `IZeClassComposer` + `IDisposable`. |
| `IClassFixture<TFixture>` (shared across tests in one class) | Either: (a) inherit `ReEntrySuite` + constructor/`IDisposable`, (b) `[LamarContainer]` / `[AutofacModule<T>]` / custom `IZeClassComposer`, or (c) `[Only(typeof(TFixture))]`. |
| `ICollectionFixture<TFixture>` + `[Collection("...")]` (shared across classes) | `[Only(typeof(TFixture))]` or custom `OnlyAttribute<TFixture, MyFixtureAttr>` (coupled with `[DependsOn(typeof(...))]` if ordering across classes is needed). |
| `ITestCaseOrderer` (v2) / `ITestMethodOrderer` (v3 4.x) | Remove custom orderer boilerplate; inherit `ReEntrySuite` and annotate methods with `[DependsOn(nameof(Step1))]`. |
| `ITestOutputHelper.WriteLine(...)` | Attach diagnostic messages via `(true, $"...")` tuple `Fact`, `AssertPassed("...")`, `Fact<T>`, or custom `IZeReporter` / `ZeUnit.Story`. |

---

## 5. Before / After Examples

### Example A: Class Fixture + Ordered Steps (`xUnit v3 4.x` $\rightarrow$ `ZeUnit`)

**Before (xUnit v3 4.x):**
```csharp
[CollectionDefinition("OrderedReEntry", DisableParallelization = true)]
public sealed class OrderedReEntryCollection;

[Collection("OrderedReEntry")]
[TestMethodOrderer(typeof(PriorityOrderer))]
public class OrderedWorkflowTests(WorkflowState state) : IClassFixture<WorkflowState>
{
    [Fact, TestPriority(1)]
    public void Step1() { state.Step = 1; Assert.Equal(1, state.Step); }

    [Fact, TestPriority(2)]
    public void Step2() { state.Step += 10; Assert.Equal(11, state.Step); }
}
```

**After (ZeUnit):**
```csharp
using ZeUnit;
using ZeUnit.Assertions;

public class OrderedWorkflowTests : ReEntrySuite
{
    private int _step;

    public Fact Step1()
    {
        _step = 1;
        return _step.Is(1);
    }

    [DependsOn(nameof(Step1))]
    public Fact Step2()
    {
        _step += 10;
        return _step.Is(11);
    }
}
```

### Example B: DI Container + Mocking Fixture (`xUnit` $\rightarrow$ `ZeUnit`)

**Before (xUnit):**
```csharp
public sealed class ServiceFixture : IDisposable
{
    public IContainer Container { get; }
    public Func<IDependency, IService> Factory { get; }
    public ServiceFixture()
    {
        var b = new ContainerBuilder();
        b.RegisterModule<ServiceModule>();
        Container = b.Build();
        Factory = Container.Resolve<Func<IDependency, IService>>();
    }
    public void Dispose() => Container.Dispose();
}

public class ServiceTests(ServiceFixture fixture) : IClassFixture<ServiceFixture>
{
    private readonly Fake<IDependency> _fake = new();

    [Fact]
    public void UsesInjectedFake()
    {
        _fake.CallsTo(d => d.Value()).Returns("ok");
        Assert.Equal("ok", fixture.Factory(_fake.FakedObject).Run());
    }
}
```

**After (ZeUnit):**
```csharp
using FakeItEasy;
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Autofac;
using ZeUnit.FakeItEasy;

[Fakes]
[AutofacModule<ServiceModule>]
public class ServiceTests(
    Func<IDependency, IService> factory,
    Fake<IDependency> fake)
{
    public Fact UsesInjectedFake()
    {
        fake.CallsTo(d => d.Value()).Returns("ok");
        return factory(fake.FakedObject).Run().Is("ok");
    }
}
```
