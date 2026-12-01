# NUnit (3, 4 & 5.x) to ZeUnit Conversion Guide

This guide covers migrating **NUnit 3, NUnit 4, and NUnit 5** test projects to ZeUnit.

---

## 1. Project & Package Migration (`.csproj`)

| NUnit | ZeUnit Equivalent |
|---|---|
| `NUnit` (`3.x` / `4.x` / `5.x`) | `ZeUnit` |
| `NUnit3TestAdapter` (`4.x` / `5.x` / `6.x`) | `ZeUnit.TestAdapter` |
| `Microsoft.NET.Test.Sdk` | `Microsoft.NET.Test.Sdk` *(keep)* |
| Manual Lamar / Autofac / FakeItEasy setup | Optional `ZeUnit.Lamar`, `ZeUnit.Autofac`, `ZeUnit.FakeItEasy`, `ZeUnit.Story` |

---

## 2. Attributes, Signatures & Discovery

| NUnit | ZeUnit | Notes |
|---|---|---|
| `[TestFixture] public class FooTests` | `public class FooTests` | `[TestFixture]` is unnecessary. |
| `[Test] public void Bar()` | `public Fact Bar()` | Drop `[Test]`; return `Fact`. |
| `[Test] public async Task BarAsync()` | `public async Task<Fact> BarAsync()` | Return `Task<Fact>`. |
| `[TestCase(a, b)]` | `[InlineData(a, b)]` | In `ZeUnit.Binders`. |
| `[TestCase(a, ExpectedResult = r)]` | `[InlineData(a, r)]` + `return actual.Is(r);` | ZeUnit methods take expected result as a parameter and return `Fact`. |
| `[Test, Ignore("reason")]` / `[Ignore("reason")]` | `[Skip("reason")]` | Valid on class or method. |
| `Assert.Ignore("reason");` | `return Is.Skipped("reason");` | Runtime skip (`ZeUnit.Assertions`). |
| `[Parallelizable(...)]` / `[NonParallelizable]` | Default concurrent waves / `[DependsOn(...)]` | See Section 5 on concurrency! |

---

## 3. Complete `Assert.That` & Constraint Model $\rightarrow$ `ZeUnit.Assertions` Mapping

| NUnit Assertion | ZeUnit Equivalent | Notes |
|---|---|---|
| `Assert.That(actual, Is.EqualTo(expected))` | `actual.Is(expected)` | Fluent receiver is `actual`. |
| `Assert.That(actual, Is.Not.EqualTo(val))` | `actual.IsNot(val)` | |
| `Assert.That(cond, Is.True)` | `cond.True()` or `return cond;` | |
| `Assert.That(cond, Is.False)` | `cond.False()` | |
| `Assert.That(obj, Is.Null)` | `obj.IsNull()` | |
| `Assert.That(obj, Is.Not.Null)` | `obj.IsNotNull()` | |
| `Assert.That(obj, Is.TypeOf<T>())` / `Is.InstanceOf<T>()` | `obj.IsType<T>()` | Narrows `Fact<T>` for chaining. |
| `Assert.That(obj, Is.Not.Null.And.TypeOf<T>().And.EqualTo(exp))` | `obj.IsNotNull().IsType<T>().Is(exp)` | Fluent `Fact<T>` chaining. |
| `Assert.That(val, Is.GreaterThan(x))` | `val.IsGreaterThan(x)` | Also `IsGreaterThanOrEqualTo`, `IsLessThan`, `IsLessThanOrEqualTo`. |
| `Assert.That(val, Is.InRange(min, max))` | `val.IsBetween(min, max)` | Inclusive range. |
| `Assert.That(s, Does.StartWith(p))` | `s.StartsWithText(p)` | Default `StringComparison.Ordinal`. |
| `Assert.That(s, Does.EndWith(p))` | `s.EndsWithText(p)` | |
| `Assert.That(s, Does.Contain(p))` | `s.ContainsText(p)` | |
| `Assert.That(s, Does.Match(rx))` | `s.MatchesRegex(rx)` | |
| `Assert.That(s, Is.Null.Or.Empty)` | `s.IsEmptyOrNull()` | Also `s.IsWhiteSpaceOrNull()`. |
| `Assert.That(seq, Is.Empty)` / `Is.Not.Empty` | `seq.IsEmpty()` / `seq.IsNotEmpty()` | |
| `Assert.That(seq, Has.Length.EqualTo(n))` / `Has.Exactly(n).Items` | `seq.HasCount(n)` | |
| `Assert.That(seq, Does.Contain(item))` | `seq.HasItem(item)` | |
| `Assert.That(actual, Is.EqualTo(expectedSeq))` | `actual.SequenceIs(expectedSeq)` | Enumerable equality. |
| `Assert.Throws<TEx>(() => Act())` | `Is<TEx>.Thrown(() => Act())` | Also `Is<TEx>.Thrown(fn, arg)`. |
| `Assert.ThrowsAsync<TEx>(async () => ...)` | `await Is<TEx>.ThrownAsync(async () => ...)` | **Note:** Make the test `async Task<Fact>` and `await` `ThrownAsync`! |
| `Assert.Multiple(() => { ... });` | `public IEnumerable<Fact> ... { yield return ...; }` | Every `yield return` is evaluated and reported. |
| `Assert.Fail("msg")` | `return (false, "msg");` | |

---

## 4. Critical Lifecycle Difference: Shared vs. Transient Instance

**Pay close attention when migrating from NUnit:**

- **NUnit default:** Creates **one** fixture instance for the whole `[TestFixture]` class (unless `[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]` is used).
- **ZeUnit default:** Creates a **new** class instance for **every** test method invocation (`TransientLifecycleFactory`).

### Lifecycle Mapping Table

| NUnit Pattern | ZeUnit Equivalent |
|---|---|
| `[SetUp]` + `[TearDown]` (per-test setup/cleanup) | Move `[SetUp]` into the class **constructor** and `[TearDown]` into **`IDisposable.Dispose()`** (matches ZeUnit's default `TransientLifecycleFactory`). |
| `[OneTimeSetUp]` + `[OneTimeTearDown]` (for DI containers or mocks) | Replace with a **Class Composer** (`[LamarContainer]`, `[AutofacModule<T>]`, `[Fakes]`, or custom `IZeClassComposer` implementing `IDisposable`). |
| `[OneTimeSetUp]` + `[OneTimeTearDown]` + mutable shared fields | Inherit **`ReEntrySuite`** (`SingletonLifecycleFactory`), run one-time setup in the constructor, and implement `IDisposable`. |
| Cross-fixture shared state | `[Only(typeof(SharedFixture))]` or `OnlyAttribute<T, TAttr>` + `[DependsOn(typeof(...))]`. |

---

## 5. Ordering, Dependencies & Concurrency

| NUnit Feature | ZeUnit Equivalent | Behavioral Difference |
|---|---|---|
| `[Order(1)]`, `[Order(2)]` (NUnit 3/4) | `[DependsOn(nameof(Step1))]` + `ReEntrySuite` | ZeUnit uses an explicit DAG (`ZeDependencyScheduler`), not numeric sorting. |
| `[DependsOnTest(nameof(Step1))]` (NUnit 5) | `[DependsOn(nameof(Step1))]` | If `Step1` fails, ZeUnit marks `Step2` as `ZeStatus.Deferred` (skipped). Note: ZeUnit has no `AllowFailure = true` option. |
| `[DependsOnFixture(typeof(SuiteA))]` (NUnit 5) | `[DependsOn(typeof(SuiteA))]` or `IDependsOn<SuiteA>` | Runs all tests in `SuiteA` before dependent class wave begins. |
| Default sequential execution | Independent tests run **concurrently** in topological waves | Audit NUnit classes for unsynchronized static state or shared files when migrating; wire sequential steps with `[DependsOn]` + `ReEntrySuite`. |

---

## 6. Data Sources (`[TestCaseSource]` / `TestCaseData`)

- File-backed `[TestCaseSource]` (loading directories, `.txt`/`.json`/`.xml` inputs, or input/expected pairs): migrate directly to **`[LoadFile]`**, **`[LoadFiles]`**, or **`[LoadFileGroups]`** — eliminating the static enumerator boilerplate entirely.
- Programmatic `[TestCaseSource]` / `[Values]` / `[Range]`: implement a custom `IZeMethodBinder` + `ZeBinderAttribute<TBinder>` (or convert small fixed cases to stacked `[InlineData]`).

---

## 7. Before / After Examples

### Example A: `[OneTimeSetUp]` DI + `[Test]` (`NUnit` $\rightarrow$ `ZeUnit`)

**Before (NUnit):**
```csharp
public class CalculatorDiTests
{
    private Container _container = null!;
    private ICalculator Calculator => _container.GetInstance<ICalculator>();

    [OneTimeSetUp]
    public void OneTimeSetUp() => _container = new Container(new CalculatorRegistry());

    [OneTimeTearDown]
    public void OneTimeTearDown() => _container.Dispose();

    [Test]
    public void AddsValues() =>
        Assert.That(Calculator.Apply<AddOperation>(1d, 2d).Value, Is.EqualTo(3d));
}
```

**After (ZeUnit):**
```csharp
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Lamar;

[LamarContainer(typeof(CalculatorRegistry))]
public class CalculatorDiTests(ICalculator calculator)
{
    public Fact AddsValues() =>
        calculator.Apply<AddOperation>(1d, 2d).Value!.Value.Is(3d);
}
```

### Example B: NUnit 5 `[DependsOnTest]` + `Assert.Multiple` (`NUnit` $\rightarrow$ `ZeUnit`)

**Before (NUnit 5):**
```csharp
public class OrderWorkflowTests
{
    private int _step;

    [Test] public void Step1() { _step = 1; Assert.That(_step, Is.EqualTo(1)); }

    [Test, DependsOnTest(nameof(Step1))]
    public void Step2()
    {
        _step += 10;
        Assert.Multiple(() =>
        {
            Assert.That(_step, Is.GreaterThan(5));
            Assert.That(_step, Is.EqualTo(11));
        });
    }
}
```

**After (ZeUnit):**
```csharp
using ZeUnit;
using ZeUnit.Assertions;

public class OrderWorkflowTests : ReEntrySuite
{
    private int _step;

    public Fact Step1()
    {
        _step = 1;
        return _step.Is(1);
    }

    [DependsOn(nameof(Step1))]
    public IEnumerable<Fact> Step2()
    {
        _step += 10;
        yield return _step.IsGreaterThan(5);
        yield return _step.Is(11);
    }
}
```

### Example C: File-Backed `[TestCaseSource]` $\rightarrow$ `[LoadFileGroups]`

**Before (NUnit):**
```csharp
public class GoldenFileTests
{
    public static IEnumerable<TestCaseData> Pairs() =>
        Directory.GetFiles("TestData/", "*.input.txt")
            .Select(f => new TestCaseData(
                File.ReadAllText(f),
                File.ReadAllText(f.Replace(".input.txt", ".expected.txt"))));

    [TestCaseSource(nameof(Pairs))]
    public void MatchesExpected(string input, string expected) =>
        Assert.That(Transform(input), Is.EqualTo(expected));
}
```

**After (ZeUnit):**
```csharp
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Binders;

public class GoldenFileTests
{
    [LoadFileGroups("TestData/")]
    public Fact MatchesExpected(
        [ExtensionFilter(".input.txt")] string input,
        [ExtensionFilter(".expected.txt")] string expected) =>
        Transform(input).Is(expected);
}
```
