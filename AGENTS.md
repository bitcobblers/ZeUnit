# AGENTS.md

Guide for coding agents working in the **ZeUnit** repository.

## 1. Project Overview

**ZeUnit** (by BitCobblers) is a functional-first, reactive (`System.Reactive`) .NET testing framework designed to bridge developer-centric unit testing and fixture-driven integration testing.

Core design principles:
- **Functional test methods**: Tests are plain `public` instance methods (no `[Fact]` / `[Test]` attribute required) that return a `Fact` (or `Task<Fact>`, `IEnumerable<Fact>`, `IObservable<Fact>`) rather than `void` + throwing `Assert.*`.
- **Composable class dependencies (Class Composers)**: Attributes implementing `ZeComposerAttribute<TComposer>` wire DI containers (Lamar, Autofac), mocks (FakeItEasy), or shared singletons (`[Only]`) into test class constructors.
- **Extensible method data binding (Method Binders)**: Attributes implementing `ZeBinderAttribute<TBinder>` supply method arguments (inline values, files, directory file groups).
- **Reactive execution & reporting**: Test runs produce `IObservable<(ZeTest, Fact)>` streams consumed by `IZeReporter` observers (`IObserver<(ZeTest, Fact)>`).

---

## 2. Repository & Solution Structure

Solution file: `ZeUnit.sln` (8 projects)

| Project | TFM | Role |
|---|---|---|
| `ZeUnit/` | `net10.0` | Core framework (`ZeBuilder`, `ZeDiscovery`, `ZeGlobal`, `ZeRunner`, `Fact`/`ZeAssert`, `Assertions/`, `Binders/` + `FileLoaders/`, `Composers/`, `TestRunners/`, `Reporters/`, `CodeView/`). |
| `ZeUnit.Autofac/` | `net10.0` | Autofac DI class composer (`AutofacModuleAttribute`, `AutofacContainerAttribute`, `AutofacContainerClassComposer`). |
| `ZeUnit.Lamar/` | `net10.0` | Lamar DI class composer (`LamarContainerAttribute`, `LamarContainerClassComposer`). |
| `ZeUnit.FakeItEasy/` | `net10.0` | FakeItEasy class composers (`FakesAttribute`/`FakesClassComposer`, `FakeAttribute<TAttribute, TType>`). |
| `ZeUnit.Runner.VisualStudio/` | `net10.0` | VSTest adapter, assembly `ZeUnit.TestAdapter` (`VisualStudioZeUnitTestAdapter`, `TestCaseBuilder`, `Constants`, `ZeUnit.TestAdapter.nuspec`). |
| `ZeUnit.Story/` | `net10.0` | Handlebars.Net HTML story reporter (`StoryReporter`, `IDocumentPart`, `CompileSource`, `StringSource`, `HandalbarsPart`, `ClassHeaderPart`, `TestRowTemplatePart`). |
| `ZeUnit.Demo/` | `net10.0` | Sample/integration test suite (58 passing tests) and standalone console runner (`Program.cs`). |
| `ZeUnit.Tests/` | `net10.0` | Intended framework unit test project; currently an empty stub containing only `Class1.cs`. |

Docs, build config, and CI/CD:
- `qwik-docs/` — Active documentation site (Qwik + Qwik City + Tailwind + MDX), built and deployed to GitHub Pages by `.github/workflows/_docfx.yml`.
- `docfx/` — Legacy DocFX configuration (not currently deployed).
- `.github/workflows/` — CI/CD (`cicd.yml`, `_test.yml`, `_nuget.yml`, `_codeql.yml`, `_docfx.yml`, `_calc-variables.yml`, `_create-release.yml`, `code_quality.yml`).
- `Directory.Build.props` — Shared MSBuild defaults (`Nullable: enable`, `ImplicitUsings: enable`; projects use the `net10.0` SDK default C# language version).
- `Directory.Packages.props` — Central package management is disabled (`ManagePackageVersionsCentrally: false`); package versions are pinned per `.csproj`.
- `qodana.yaml` — JetBrains Qodana (`jetbrains/qodana-dotnet:2023.3`) inspection rules.

---

## 3. Architecture & Execution Pipeline

### Test Return Types & Runners (`ZeTestRunner` / `DefaultTestRunnerDiscovery`)
`DefaultTestRunnerDiscovery` reflects `ZeUnit`'s assembly for non-abstract `ZeTestRunner` subclasses:

| Runner | Return Type | Semantics |
|---|---|---|
| `ObjectTestRunner` | `Fact` | One, Now |
| `TaskTestRunner` | `Task<Fact>` | One, Later |
| `EnumerableTestRunner` | `IEnumerable<Fact>` | Many, Now |
| `ObservableTestRunner` | `IObservable<Fact>` | Many, Later |

### Discovery (`ZeDiscovery`)
1. Scans assemblies via `FromAssembly` / `FromAssemblies` for `public` instance methods whose `ReturnType` is in `SupportedTypes()` (filtering out `type.Namespace == "ZeUnit"` and any custom `.Where(...)` predicates).
2. Parses `.cs` files under the `.sln` root using `ZeCodeSolutionProvider` and `FileIndexParser` (`ZeUnit/CodeView/FileIndex.cs`) to populate `MethodCodeInfo` (file path, line number) for VSTest source navigation.
3. Resolves class lifecycle (`IZeLifecycle<TFactory>`, defaulting to `TransientLifecycleFactory` + `ComposerClassFactory`), dependency metadata (`ZeDependencyChainParser`), and method binders (`ComposerMethodFactory` -> `IZeMethodBinder`, defaulting to `CoreMethodComposer`).
4. Emits `ZeTest` entries named `{Namespace}::{ClassName}::{MethodName}-{BinderName}.{Key}.{Index}`.

### Class Composition (`IZeClassComposer` / `ZeComposerAttribute`)
- Attributes deriving from `ZeComposerAttribute<TComposer>` on a test class are grouped by `Activator` type in `ComposerClassFactory`.
- `TransientLifecycleFactory.Get()` iterates constructors sorted by fewest parameters and resolves each parameter from the first composer returning a non-null instance.
- Implemented composers:
  - `[Only(typeof(T))]` / `OnlyAttribute<TType, TAttribute>` -> `SingletonComposer<TAttribute>` backed by `ZeSingletonContainer.State`
  - `[LamarContainer(typeof(TRegistry))]` -> `LamarContainerClassComposer`
  - `[AutofacModule<TModule>]` / `[AutofacModule(typeof(TModule))]` -> `AutofacContainerClassComposer`
  - `[Fakes]` -> `FakesClassComposer` (creates `Fake<T>` instances on demand)
  - `FakeAttribute<TAttribute, TType>` -> `SingletonComposer<TAttribute>` (pre-configured `Fake<TType>`)

### Method Binding (`IZeMethodBinder` / `ZeBinderAttribute`)
- Attributes deriving from `ZeBinderAttribute<TBinder>` yield `MethodBinderInfo(Key, Arguments)` per test invocation:
  - `[InlineData(...)]` -> `InlineDataMethodComposer`
  - `[LoadFile("...")]` -> `LoadFileMethodComposer`
  - `[LoadFiles("dir/")]` -> `LoadDirectoryMethodComposer<LoadSingleFileFromDirectoryFileMapper>`
  - `[LoadFileGroups("dir/")]` + `[ExtensionFilter(".ext")]` -> `LoadDirectoryMethodComposer<LoadFileGroupsFromDirectoryFileMapper>`
- File parameter types are loaded via `IZeFileLoader` implementations in `ZeUnit/Binders/FileLoaders/`: `Stream`, `FileStream`, `byte[]`, `string`, `XDocument`, `JsonObject`, XML POCO (`DeserializeXmlLoad`), JSON POCO (`DeserializeJsonLoad`), and `NullFileLoader` fallback.

### Execution & Reporting (`ZeGlobal.Unit`, `ZeRunner`, `IZeReporter`)
- `ZeGlobal.Unit(ZeBuilder)` groups discovered tests by `(Class, ClassFactory)`, invokes `ZeRunner.Run(test, factory)` for each, merges streams via `Observable.Merge`, and taps `.Do(reporter)`.
- Reporters implement `IZeReporter : IObserver<(ZeTest, Fact)>`: `CompoundReporter`, `ConsoleReporter`, `TeamCityReporter`, and `ZeUnit.Story.StoryReporter`.
- IDE and `dotnet test` execution uses `VisualStudioZeUnitTestAdapter` (`ITestDiscoverer`, `ITestExecutor`, `executor://ZeUnit`).

### Facts & Assertions (`Fact`, `Fact<TType>`, `ZeAssert`, `ZeUnit.Assertions`)
- `Fact` implements `IEnumerable<ZeAssert>` and computes `State` from its assertions (`AssertPassed`, `AssertFailed`, `AssertError`, `AssertSkipped`).
- Implicit operators convert `bool` and `(bool Outcome, string Message)` to `Fact`.
- Fluent extensions in `ZeUnit/Assertions/`: `Is`, `IsType<TExpected>`, `IsNull`, `IsNotNull`, `True`, `False`, `IsNotEmpty`, `Is.Skipped`, and `Is<TException>.Thrown`.

---

## 4. Build, Test & Documentation Commands

- **Build solution**:
  ```bash
  dotnet build ZeUnit.sln
  ```
  - In sandboxed Linux environments where `GitVersion.MSBuild` (`7.0.1` in `ZeUnit.Demo`) fails to create its named `Global\gitversion...` mutex, disable the GitVersion task:
    ```bash
    dotnet build ZeUnit.sln -p:DisableGitVersionTask=true
    ```
- **Run tests** (currently hosted in `ZeUnit.Demo`):
  ```bash
  dotnet test ZeUnit.Demo/ZeUnit.Demo.csproj --no-build
  ```
  - **Side-effect warning**: Running `ZeUnit.Demo` as an executable (`dotnet run --project ZeUnit.Demo`) invokes `StoryReporter` and overwrites the tracked `ZeUnit.Demo/story.html` file.
- **Documentation site (`qwik-docs/`)**:
  ```bash
  cd qwik-docs
  npm install
  npm run dev         # local SSR dev server
  npm run build       # static build (outputs to qwik-docs/dist)
  npm run build.types # TypeScript type check
  npm run lint        # ESLint
  ```
- **Code quality**: `.github/workflows/code_quality.yml` runs Qodana (`qodana.yaml`), enforcing target-typed `new`, collection expressions, `Array.Empty<T>()`, `is` pattern checks, get-only auto-properties, `readonly` fields, UTF-8 string literals, etc.

---

## 5. Conventions & Extension Points

- All projects target `net10.0` and inherit `Nullable: enable` and `ImplicitUsings: enable` from `Directory.Build.props`.
- Extension points:
  - **Assertion**: Add a static extension method in `ZeUnit/Assertions/` returning `Fact` or `Fact<TType>`.
  - **Class Composer**: Subclass `ZeComposerAttribute<TComposer>` and implement `IZeClassComposer` (or extend `ZeClassComposer<TAttribute>`).
  - **Method Binder**: Subclass `ZeBinderAttribute<TBinder>` and implement `IZeMethodBinder`.
  - **Test Runner**: Subclass `ZeTestRunner<TReturnType>` inside `ZeUnit` (or supply a custom `IZeTestRunnerDiscovery` to `ZeBuilder`).
  - **Reporter**: Implement `IZeReporter` and pass to `ZeBuilder.With(...)`.

---

## 6. Known Bugs & Unfinished Elements

### Core Execution, Lifecycle & Discovery
- **`SingletonLifecycleFactory` unimplemented** (`ZeUnit/SingletonLifecycleFactory.cs`): `Get()` and `Dispose()` throw `NotImplementedException`, so `ReEntrySuite` cannot run.
- **Broken open-generic lifecycle & dependency detection** (`ZeUnit/ZeDiscovery.cs`):
  - `n.IsAssignableFrom(typeof(IZeLifecycle<>))` and `n.IsAssignableFrom(typeof(IDependsOn<>))` always evaluate `false` for closed generic interfaces (should check `n.IsGenericType && n.GetGenericTypeDefinition() == typeof(...)`).
  - `Activator.CreateInstance(lifecycle)` assumes a parameterless constructor, which neither `TransientLifecycleFactory` nor `SingletonLifecycleFactory` has.
- **`DependsOn` is non-functional**:
  - `DependsOnAttribute(string method)` leaves `ClassType` null, causing a `NullReferenceException` in `ZeDependencyChainParser.Parse` (`n.ClassType.FullName`).
  - `ZeTest.DependsOn` is never read by `ZeGlobal`, `ZeRunner`, or `VisualStudioZeUnitTestAdapter` — there is no dependency graph ordering or `ZeStatus.Deferred` handling.
- **`SkipAttribute`, `Is.Skipped`, and status aggregation**:
  - `AssertSkipped` (`ZeUnit/AssertPassed.cs`) sets `Status = ZeStatus.Passed` instead of `ZeStatus.Skipped`.
  - `AssertError` (`ZeUnit/AssertError.cs`) sets `Status = ZeStatus.Failed` instead of `ZeStatus.Error`.
  - `Fact.State` (`ZeUnit/Fact.cs`) only checks `ZeStatus.Failed`, ignoring `Skipped`, `Deferred`, and `Error`.
  - `ZeDiscovery` only checks method-level `[Skip]` (ignoring class-level `[Skip]`, despite `AttributeTargets.Class`), and `ZeRunner` / `VisualStudioZeUnitTestAdapter` never check `ZeTest.Skipped`.
- **`EnumerableTestRunner` drops results** (`ZeUnit/TestRunners/EnumerableTestRunner.cs`): Uses `AsyncSubject<(ZeTest, Fact)>`, which only emits the final `Fact` on completion and discards all earlier yielded facts.
- **`ComposerClassFactory` bug** (`ZeUnit/ComposerClassFactory.cs`): Checks `typeof(ZeBinderAttribute)` instead of `typeof(ZeComposerAttribute)` when matching single-attribute constructors.
- **`TransientLifecycleFactory` issues** (`ZeUnit/TransientLifecycleFactory.cs`):
  - Single-parameter `IEnumerable` check (`typeof(IEnumerable).IsAssignableFrom(...)`) matches `string` and wraps arguments as `object[][]`.
  - `Dispose()` is empty and `IZeClassComposer` does not extend `IDisposable`, leaking DI containers (`AutofacContainerClassComposer`, `LamarContainerClassComposer`).
- **`ZeSingletonContainer` / `OnlyAttribute`** (`ZeUnit/Composers/`): Global static non-thread-safe dictionary with no isolation/reset; `OnlyAttribute.Compose()` catches exceptions and stores the `Exception` object as the singleton instance.

### Assertions (`ZeUnit/Assertions/`)
- `TrueFalseCondition.False()` is inverted (`result.Value ? AssertPassed : AssertFailed`).
- `EqualsType.IsType<TExpected>(this Fact)` returns non-generic `Fact` instead of `Fact<TExpected>`, breaking typed fluent chains like `x.IsType<string>().Is("a")`.
- `EqualsValue.Is` calls `expected!.Equals(result.Value)`, throwing `NullReferenceException` if `expected` is `null`.
- Assertion coverage is minimal (no inequality, numeric/date comparisons, string matching, collection assertions, or async `ThrownAsync`).

### Binders, FileLoaders & CodeView
- `LoadFileMethodComposer` (`ZeUnit/Binders/LoadFileMethodComposer.cs`) emits placeholder key `"FileName:???"` instead of actual file names, and `LoadFileMethodComposer` / `LoadDirectoryMethodComposer` / `CoreMethodComposer` / `InlineDataMethodComposer` all have empty `Dispose(bool)` TODO stubs (`IZeMethodBinder.Dispose()` is never invoked).
- `XDocumentFileLoader` (`ZeUnit/Binders/FileLoaders/XDocumentFileLoader.cs`) calls `XDocument.Load(file.OpenText().ReadToEnd())` — `XDocument.Load(string)` treats the string as a URI/path rather than XML text (should be `XDocument.Parse` or `XDocument.Load(stream)`), and file loaders leak open streams/`StreamReader`s.
- `ZeDiscovery` has `// TODO: need to do away with this.` on `IndexTracker`, which is re-instantiated per method rather than shared across methods.
- `ZeCodeSolutionProvider` (`ZeUnit/CodeView/FileIndex.cs`) throws `NullReferenceException` if no `.sln` exists in ancestor directories, recursively scans `bin/`/`obj/`/`node_modules/`/`.git/`, and leaks `PhysicalFileProvider` instances.

### Reporters & Extension Packages
- `HtmlFileReporter` (`ZeUnit/Reporters/HtmlFileReporter.cs`) is completely commented out; `TeamCityReporter` (`ZeUnit/Reporters/TeamCityReporter.cs`) is a placeholder that does not emit TeamCity service messages.
- **`ZeUnit.Autofac`**: `AutofacContainerClassComposer` only reads `AutofacModuleAttribute` and ignores `AutofacContainerAttribute`; `Get()` calls `container.Resolve(...)` instead of `ResolveOptional(...)`, throwing instead of falling back to subsequent composers.
- **`ZeUnit.Lamar`**: `LamarContainerClassComposer.Get()` calls `container.GetInstance(...)` instead of `TryGetInstance(...)`, breaking multi-composer composition.
- **`ZeUnit.FakeItEasy`**: `FakeClassComposer.cs` is commented out; `FakeAttribute<TAttribute, TType>` shares state via global static `SingletonComposer`.
- **`ZeUnit.Story`**: `StoryReporter.OnError` throws `NotImplementedException`; `HandalbarsPart` has a typo in its class name; 6 template classes (`ClassHeaderPart`, `CompileSource`, `HandalbarsPart`, `IDocumentPart`, `StringSource`, `TestRowTemplatePart`) sit in the global namespace; `TestRowTemplatePart` uses `{{Message}}` while `StoryReporter` passes lowercase `message`.

### VSTest Adapter (`ZeUnit.Runner.VisualStudio`)
- `VisualStudioZeUnitTestAdapter.Cancel()` is an empty stub.
- `RunTests(IEnumerable<string>?, ...)` ignores `runContext.GetTestCaseFilter(...)`, so `dotnet test --filter` has no effect and always executes all 58 tests.
- Ignores `zeTest.Skipped`, omits `frameworkHandle.RecordStart(testCase)`, does not populate `TestResult.ErrorMessage` / `ErrorStackTrace` on failure, and mutates/records a single `TestResult` repeatedly for multi-fact (`IEnumerable<Fact>` / `IObservable<Fact>`) methods.
- `TestCaseBuilder.Build` falls back `CodeFilePath` to `test.Name` when `CodeInfo` is null.
- `ZeUnit.TestAdapter.nuspec` hardcodes `<dependency id="ZeUnit" version="0.2.4" />` and placeholder metadata.

### Tests, Packaging, CI & Documentation
- `ZeUnit.Tests` has no `Microsoft.NET.Test.Sdk`, no test adapter reference, and zero tests (`Class1.cs` only).
- `ZeUnit.Demo/ObservableTests/ObservableTests.cs` is completely commented out (to avoid CI hangs around skipped/observable tests).
- `Directory.Packages.props` is disabled (`false`) and lists unused Roslyn analyzer packages; `qwik-docs/` vs legacy `docfx/` cleanup is incomplete.
- `qwik-docs/`: 14 of 18 doc/case-study pages still show `<Warning title="Under Construction">`, several are stubs (`building-method-binders`, `core-reporting`, `customizing-reporting`, `functional-first`, `lamar-dependency-injection`, `returning-results`), `navigation.ts` links to missing routes (`/docs/custom-test-lifecycle/`, `/docs/tailored-reporting/`), and doc prose references unimplemented/renamed APIs (`[Singleton]`, `OrderedSuite`, `IZeDependency<>`). Legacy `docfx/` folder is unused.
