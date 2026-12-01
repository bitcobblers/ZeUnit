# Assertions, Return Types, Lifecycles & Dependencies

## 1. Supported Test Return Types

`DefaultTestRunnerDiscovery` discovers `public` instance methods on `public` classes returning one of four types:

| Return Type | Runner | Semantics |
|---|---|---|
| `Fact` | `ObjectTestRunner` | One synchronous test result. |
| `Task<Fact>` | `TaskTestRunner` | One asynchronous test result. |
| `IEnumerable<Fact>` | `EnumerableTestRunner` | Multiple synchronous `Fact`s emitted per test method (e.g., `yield return`). |
| `IObservable<Fact>` | `ObservableTestRunner` | Reactive stream of `Fact`s (must complete; `LastOrDefault` / all items are observed). |

> **Important:** Any `public` instance helper method on a test class that returns `Fact`, `Task<Fact>`, `IEnumerable<Fact>`, or `IObservable<Fact>` will be discovered and executed as a test! Keep helper methods `private` or `internal` (or return non-test types like `bool`/`void`/domain values).

## 2. Assertions (`ZeUnit.Assertions`)

### Value, Boolean, Null & Type Assertions

| Method / Operator | Behavior | Notes |
|---|---|---|
| `actual.Is(expected)` | Equality check (`EqualityComparer<T>.Default`) | Returns `Fact<TType>` for chaining. |
| `actual.IsNot(unexpected)` | Inequality check | Chainable on `Fact<TType>`. |
| `boolValue.True(message?)` | Asserts `true` | Chainable on `Fact<bool>`. |
| `boolValue.False(message?)` | Asserts `false` | Chainable on `Fact<bool>`. |
| `return cond;` | Implicit `bool` $\rightarrow$ `Fact` | Produces `Fact.Passed` if true, failed `Fact<bool>` if false. |
| `return (cond, "msg");` | Implicit `(bool Outcome, string Message)` $\rightarrow$ `Fact` | Attaches custom pass/fail message. |
| `actual.IsNull()` | Asserts `null` | Works on values, `Fact<T>`, and `Fact`. |
| `actual.IsNotNull()` | Asserts non-`null` | Chainable on `Fact<T>` and `Fact`. |
| `actual.IsType<TExpected>()` | Asserts exact/assignable runtime type (`actual is TExpected`) | **Narrows** `Fact<TExpected>` so subsequent chained assertions work on `TExpected`! |

### Comparable Assertions (`IComparable<T>` / `IComparable`)

- `actual.IsGreaterThan(threshold)`
- `actual.IsGreaterThanOrEqualTo(threshold)`
- `actual.IsLessThan(threshold)`
- `actual.IsLessThanOrEqualTo(threshold)`
- `actual.IsBetween(min, max)` *(inclusive `[min, max]`)*

All have both value overloads and `Fact<TType>` chaining overloads.

### String Assertions

All default to `StringComparison.Ordinal` and support chaining on `Fact<string?>`:

- `actual.ContainsText(expected, comparison = StringComparison.Ordinal)`
- `actual.StartsWithText(expected, comparison = StringComparison.Ordinal)`
- `actual.EndsWithText(expected, comparison = StringComparison.Ordinal)`
- `actual.MatchesRegex(pattern)`
- `actual.IsEmptyOrNull()`
- `actual.IsWhiteSpaceOrNull()`

### Enumerable / Collection Assertions

All work on `IEnumerable<TType>` and chain on `Fact<IEnumerable<TType>>`:

- `seq.IsNotEmpty()`
- `seq.IsEmpty()`
- `seq.HasCount(expectedCount)`
- `seq.HasItem(expected)`
- `seq.SequenceIs(expected)`

### Exception Assertions (`Is<TException>`)

- `Is<TException>.Thrown(action)`
- `Is<TException>.Thrown(fn)` (`Func<TType>`)
- `Is<TException>.Thrown(fn, arg1)` (supports 1 to 4 typed arguments: `Func<T1, ..., TResult>`)
- `await Is<TException>.ThrownAsync(asyncAction)` (`Func<Task>` or `Func<Task<TResult>>`)

Checks `ex.GetType().IsAssignableTo(typeof(TException))` (so subclasses of `TException` pass).

### Skipping Tests

- **Static / Attribute skip**: `[Skip]` or `[Skip("reason")]` on a class or method. `ZeRunner` emits `AssertSkipped` without constructing the class or invoking the method.
- **Runtime / Conditional skip**: `return Is.Skipped("reason");` inside any test method.

### Chaining vs. Multiple Assertions (`IEnumerable<Fact>`)

`Fact<TType>` carries the typed subject `Value` across chained assertions:

```csharp
public Fact ValidatesPayload(object raw) =>
    raw.IsNotNull()
       .IsType<string>()
       .StartsWithText("ORD-")
       .MatchesRegex(@"^ORD-\d{4}$");
```

When asserting **independent** values in one test, return `IEnumerable<Fact>` with `yield return` (every `Fact` is evaluated and reported; none are short-circuited or overwritten):

```csharp
public IEnumerable<Fact> ValidatesOrderSummary()
{
    var order = CreateOrder();
    yield return order.Id.IsNotNull();
    yield return order.Lines.HasCount(2);
    yield return order.Total.IsGreaterThan(0m);
}
```

### Writing Custom Assertion Extensions

Place static extension methods returning `Fact` or `Fact<TType>` in a `*.Assertions` namespace:

```csharp
using ZeUnit;

public static class MoneyAssertions
{
    public static Fact<decimal> IsPositiveCurrency(this decimal amount) =>
        amount > 0m
            ? new Fact<decimal>(amount).Assert(AssertPassed.Default)
            : new Fact<decimal>(amount).Assert(new AssertFailed($"Expected positive amount, got {amount}"));

    public static Fact<decimal> IsPositiveCurrency(this Fact<decimal> result) =>
        result.Value > 0m
            ? result.Assert(AssertPassed.Default)
            : result.Assert(new AssertFailed($"Expected positive amount, got {result.Value}"));
}
```

*(Note: `Fact` is `IEnumerable<ZeAssert>` and computes `State` from its assertions in priority order: `Error > Failed > Deferred > Skipped > Passed`.)*

---

## 3. Class Lifecycles

### Transient (Default)

By default, `ZeDiscovery` assigns `TransientLifecycleFactory`:
- A **fresh class instance** is constructed for each test method (and each binder invocation).
- Any created instance implementing `IDisposable`, along with the `ComposerClassFactory` (and any `IDisposable` composers like Lamar/Autofac containers), is disposed when the test run completes.

### Shared Class Instance (`ReEntrySuite`)

Inherit `ReEntrySuite` (`IZeLifecycle<SingletonLifecycleFactory>`) when a class acts as a stateful step-by-step scenario where multiple methods mutate shared fields or properties:

```csharp
public class CheckoutWorkflowTests : ReEntrySuite
{
    private Guid _cartId;

    public Fact Step1_CreateCart()
    {
        _cartId = Guid.NewGuid();
        return _cartId.IsNot(Guid.Empty);
    }

    [DependsOn(nameof(Step1_CreateCart))]
    public Fact Step2_AddItem() =>
        _cartId.IsNot(Guid.Empty);
}
```

`SingletonLifecycleFactory` constructs one instance under a lock, reuses it across all methods of that class, and disposes it (`IDisposable`) plus the `ComposerClassFactory` on teardown.

### Custom Lifecycles (`IZeLifecycle<TFactory>`)

Implement `IZeClassFactory` (`object Get()`, `void Dispose()`) and attach `IZeLifecycle<TFactory>` to a test class or base class. `ZeDiscovery.CreateLifecycleFactory` resolves constructors in this order:
1. `(TypeInfo, ComposerClassFactory)`
2. `(TypeInfo)`
3. `()`

---

## 4. Ordering & Dependency Waves (`ZeDependencyScheduler`)

ZeUnit has no numeric `[Order(1)]` attribute. Instead, express explicit dependencies and let `ZeDependencyScheduler` run independent tests concurrently in topological waves:

| Scope | Syntax | Matches |
|---|---|---|
| Same-class method | `[DependsOn(nameof(Step1))]` | `{CurrentClassFullName}:Step1` |
| Cross-class suite | `[DependsOn(typeof(SetupSuite))]` | All tests in `SetupSuite` |
| Cross-class interface | `public class SuiteB : IDependsOn<SuiteA>` | All tests in `SuiteA` |

**Execution semantics:**
- Tests with `inDegree == 0` run concurrently in Wave 1 (`Task.WhenAll`).
- Tests whose prerequisites all passed unlock in subsequent waves.
- If a prerequisite has status `Failed`, `Error`, or `Deferred`, dependent tests are **not executed** and emit `ZeStatus.Deferred` (`AssertDeferred`).
- Circular dependencies emit `ZeStatus.Error`.
