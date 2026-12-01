# Class Composers, Method Binders & Dependency Injection

ZeUnit separates **class-level dependency wiring** (composers) from **method-level test data expansion** (binders).

---

## 1. How Class Dependency Injection Works

1. `ComposerClassFactory` inspects all attributes on the test class deriving from `ZeComposerAttribute`.
2. Attributes are grouped by their `Activator` (`IZeClassComposer` implementation type).
3. When `TransientLifecycleFactory` (or `SingletonLifecycleFactory`) creates the test class, constructors are sorted by **fewest parameters first**.
4. For each constructor parameter, `ComposerClassFactory.Get(ParameterInfo)` queries every attached `IZeClassComposer` in attribute group order and picks the **first non-null** instance returned by `composer.Get(param.ParameterType)`.
5. If all parameters of a constructor resolve, that constructor is invoked; otherwise the next constructor is tried (falling back to `Activator.CreateInstance` if a parameterless constructor exists).
6. When the class factory finishes, every `IZeClassComposer` implementing `IDisposable` is disposed automatically.

> **Key rule:** You can stack multiple composer attributes (Lamar + FakeItEasy + `[Only]` + custom composers) on the same test class. Composers should return `null` for types they do not own so resolution cleanly falls through.

---

## 2. Built-in DI, Mocking & Singleton Composers

### Lamar (`ZeUnit.Lamar`)

```csharp
using Lamar;
using ZeUnit;
using ZeUnit.Assertions;
using ZeUnit.Lamar;

public class AppRegistry : ServiceRegistry
{
    public AppRegistry()
    {
        For<IClock>().Use<SystemClock>();
        For<IOrderService>().Use<OrderService>();
    }
}

[LamarContainer(typeof(AppRegistry))]
public class OrderServiceTests(IOrderService orders)
{
    public Fact PlacesOrder() => orders.Place("SKU-1").True();
}
```

- Multiple `[LamarContainer(typeof(...))]` attributes can be stacked; `LamarContainerClassComposer` configures each `ServiceRegistry` into one `Container` and disposes it at cleanup.
- Calls `container.TryGetInstance(type)` so unregistered types return `null` and fall through to other composers.

### Autofac (`ZeUnit.Autofac`)

Use `[AutofacModule<TModule>]` (preferred generic form), `[AutofacModule(typeof(TModule))]`, or `[AutofacContainer(typeof(TModule))]` where `TModule : Autofac.Module`:

```csharp
using Autofac;
using ZeUnit;
using ZeUnit.Autofac;

public class BillingModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<BillingService>().As<IBillingService>();
    }
}

[AutofacModule<BillingModule>]
public class BillingTests(IBillingService billing)
{
    public Fact ComputesTax() => billing.CalculateTax(100m).Is(8m);
}
```

- Uses `container.ResolveOptional(type)` so unresolved types return `null` and fall through.

### FakeItEasy (`ZeUnit.FakeItEasy`)

- **On-demand fakes with `[Fakes]`**: Creates a new `Fake<T>` instance whenever a constructor requests `Fake<T>`:

  ```csharp
  using FakeItEasy;
  using ZeUnit;
  using ZeUnit.Assertions;
  using ZeUnit.FakeItEasy;

  [Fakes]
  public class PaymentProcessorTests(Fake<IPaymentGateway> gatewayFake)
  {
      public Fact ChargesCard()
      {
          gatewayFake.CallsTo(g => g.Charge(10m)).Returns(true);
          var sut = new PaymentProcessor(gatewayFake.FakedObject);
          return sut.Pay(10m).True();
      }
  }
  ```

- **Reusable pre-configured fakes with `FakeAttribute<TAttribute, TType>`**: Encapsulate common stub setups into declarative attributes:

  ```csharp
  public sealed class HealthyGatewayAttribute : FakeAttribute<HealthyGatewayAttribute, IPaymentGateway>
  {
      protected override Fake<IPaymentGateway> Build(Fake<IPaymentGateway> fake)
      {
          fake.CallsTo(g => g.Charge(A<decimal>._)).Returns(true);
          return fake;
      }
  }

  [HealthyGateway]
  public class CheckoutTests(Fake<IPaymentGateway> gatewayFake)
  {
      public Fact SucceedsWithHealthyGateway() =>
          new PaymentProcessor(gatewayFake.FakedObject).Pay(25m).True();
  }
  ```

### Signature Pattern: Partial DI Composition (`Container` + `[Fakes]`)

Combine a real DI container (`[AutofacModule<T>]` or `[LamarContainer]`) with `[Fakes]`. Autofac natively supports `Func<TDep, TSut>` delegate factories so the DI container wires all real dependencies while letting the test supply a `Fake<TDep>` for the specific boundary under test:

```csharp
[Fakes]
[AutofacModule<ServiceModule>]
public class ServiceIntegrationTests(
    Func<IExternalApiClient, IOrderWorkflow> workflowFactory,
    Fake<IExternalApiClient> apiFake)
{
    public Fact UsesStubbedExternalApiWithRealGraph()
    {
        apiFake.CallsTo(c => c.CheckInventory("SKU-1")).Returns(true);
        var workflow = workflowFactory(apiFake.FakedObject);
        return workflow.Reserve("SKU-1").True();
    }
}
```

### Cross-Suite Singletons (`[Only]` and `OnlyAttribute<TType, TAttribute>`)

Share a singleton instance across multiple test classes in a run via `ZeSingletonContainer.State`:

```csharp
[Only(typeof(DatabaseContainerFixture))]
[DependsOn(typeof(DatabaseMigrationTests))]
public class RepositoryIntegrationTests(DatabaseContainerFixture db)
{
    public Fact QueriesMigratedSchema() => db.Ping().True();
}
```

For custom construction logic, subclass `OnlyAttribute<TType, TAttribute>`:

```csharp
public sealed class SharedTestServerAttribute : OnlyAttribute<TestServerHost, SharedTestServerAttribute>
{
    protected override TestServerHost Compose() => TestServerHost.Start();
}
```

> **Note:** `ZeSingletonContainer.State` is process-global (`ConcurrentDictionary<Type, object>`). If running multiple isolated `ZeBuilder` suites in the same process, call `ZeSingletonContainer.Reset()` between runs.

---

## 3. Writing Custom Class Composers

Implement `IZeClassComposer` (or extend `ZeClassComposer<TAttribute>`) and a `ZeComposerAttribute<TComposer>` attribute.

### Constructor Activation Rules (`ComposerClassFactory`)

`ComposerClassFactory` orders public constructors by **fewest parameters** and supports:
1. `()` — parameterless
2. `(IEnumerable<ZeComposerAttribute> attributes)` or `(ZeComposerAttribute[] attributes)` — one composer receives all matching attributes on the class
3. `(ZeComposerAttribute attribute)` (or assignable derived type) — one composer instantiated per attribute

> **Rule:** Define **only the intended public constructor** on your composer. Adding a parameterless constructor alongside a parameterized one causes `ComposerClassFactory` to pick the parameterless one!

### Complete Recipe: `Microsoft.Extensions.DependencyInjection` Composer

If a codebase uses `IServiceCollection` / `ServiceProvider` instead of Lamar or Autofac, build a reusable composer in ~35 lines:

```csharp
using Microsoft.Extensions.DependencyInjection;
using ZeUnit;
using ZeUnit.Composers;

public interface IServiceConfigurator
{
    void Configure(IServiceCollection services);
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class ServiceCollectionAttribute<TConfigurator>()
    : ZeComposerAttribute<ServiceCollectionComposer>
    where TConfigurator : IServiceConfigurator, new()
{
    public Type ConfiguratorType { get; } = typeof(TConfigurator);
}

public sealed class ServiceCollectionComposer : IZeClassComposer, IDisposable
{
    private readonly ServiceProvider _provider;

    public ServiceCollectionComposer(ZeComposerAttribute[] attributes)
    {
        var services = new ServiceCollection();
        foreach (var attr in attributes)
        {
            var configuratorType = (Type)attr.GetType().GetProperty("ConfiguratorType")!.GetValue(attr)!;
            var configurator = (IServiceConfigurator)Activator.CreateInstance(configuratorType)!;
            configurator.Configure(services);
        }
        _provider = services.BuildServiceProvider();
    }

    public object? Get(Type args) => _provider.GetService(args);

    public void Dispose() => _provider.Dispose();
}
```

*(Returning `_provider.GetService(args)` returns `null` for unregistered types, preserving fall-through to `[Fakes]` or other composers.)*

---

## 4. Writing Custom Method Binders (Method Composers)

Method binders generate parameterized test invocations (`MethodBinderInfo`) for a test method during `ZeDiscovery`.

### Constructor Activation Gotcha (`ComposerMethodFactory`)

`ComposerMethodFactory` inspects constructors sorted by fewest parameters and checks:
1. `()` — parameterless
2. `typeof(IEnumerable).IsAssignableFrom(paramType)` — receives `ZeBinderAttribute[]` (all attributes of this binder type on the method)
3. **`typeof(ZeBinderAttribute) == paramType`** — exact type match required!

> **Critical:** When taking a single attribute, the constructor parameter **must** be typed as `ZeBinderAttribute` (NOT your derived attribute class), and cast inside the body (`_attr = (MyBinderAttribute)attribute;`). Taking a derived class throws `ArgumentException` at discovery time!

### Deferred Argument Resolution

`MethodBinderInfo` has two constructors:
- `new MethodBinderInfo(key, object[] arguments)` — eager (fine for small inline constants)
- `new MethodBinderInfo(key, Func<object[]> argumentsFactory)` — **deferred** (arguments are materialized only when the test executes, keeping discovery fast and avoiding premature file handles/streams)

### Example Custom Method Binder

```csharp
using System.Reflection;
using ZeUnit;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class MatrixPairsAttribute(params int[] values)
    : ZeBinderAttribute<MatrixPairsBinder>
{
    public int[] Values { get; } = values;
}

public sealed class MatrixPairsBinder(ZeBinderAttribute attribute) : IZeMethodBinder
{
    private readonly MatrixPairsAttribute _attr = (MatrixPairsAttribute)attribute;

    public IEnumerable<MethodBinderInfo> Get(MethodInfo method)
    {
        foreach (var a in _attr.Values)
        {
            foreach (var b in _attr.Values)
            {
                yield return new MethodBinderInfo($"{a}x{b}", [a, b]);
            }
        }
    }

    public void Dispose() { }
}
```
